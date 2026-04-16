# CAPSULE Worked Example: OrderProcessing

This document walks through a complete, concrete application of the CAPSULE pattern — one capsule, end-to-end, using C# / .NET conventions. TypeScript equivalents are in [`docs/stacks/typescript.md`](./stacks/typescript.md).

---

## Scenario

We are building an e-commerce SaaS platform. We need to implement the ability to create an order. This is owned entirely by the `OrderProcessing` capsule.

Once the order is created, `BillingEngine` needs to charge the customer. We will **not** implement `BillingEngine` here — the point is to show how `OrderProcessing` signals it without knowing it exists.

---

## Folder Structure

```
/Features
  /OrderProcessing
    /Api
      OrderEndpoints.cs
    /Application
      CreateOrderCommand.cs
      CreateOrderHandler.cs
    /Domain
      Order.cs
      OrderStatus.cs
      OrderItem.cs
    /Validation
      CreateOrderValidator.cs
    /Data
      OrderRepository.cs
      /Migrations
        0001_CreateOrdersTable.sql
    /Contracts
      IOrderRepository.cs
    /Tests
      CreateOrderHandlerTests.cs
      CreateOrderValidatorTests.cs
    CapsuleRegistration.cs
```

---

## Step 1 — Domain

The domain is internal to the capsule. No other capsule references these types.

```csharp
// /Features/OrderProcessing/Domain/OrderStatus.cs
public enum OrderStatus { Pending, Confirmed, Cancelled }

// /Features/OrderProcessing/Domain/OrderItem.cs
public record OrderItem(string Sku, int Quantity, decimal UnitPrice);

// /Features/OrderProcessing/Domain/Order.cs
public class Order
{
    public Guid Id { get; private set; }
    public string CustomerId { get; private set; }
    public OrderStatus Status { get; private set; }
    public IReadOnlyList<OrderItem> Items { get; private set; }
    public decimal Total => Items.Sum(i => i.Quantity * i.UnitPrice);
    public DateTimeOffset CreatedAt { get; private set; }

    private Order() { } // for ORM

    public static Order Create(string customerId, IEnumerable<OrderItem> items)
    {
        if (string.IsNullOrWhiteSpace(customerId))
            throw new ArgumentException("CustomerId is required");

        return new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            Status = OrderStatus.Pending,
            Items = items.ToList().AsReadOnly(),
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
```

---

## Step 2 — Capsule-Local Contract (Repository Interface)

This interface lives in the capsule's own `/Contracts` folder. It is not shared — only `OrderProcessing` uses it.

```csharp
// /Features/OrderProcessing/Contracts/IOrderRepository.cs
public interface IOrderRepository
{
    Task AddAsync(Order order, CancellationToken ct = default);
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);
}
```

---

## Step 3 — Application Layer (Command + Handler)

```csharp
// /Features/OrderProcessing/Application/CreateOrderCommand.cs
//
// [RequiresRole] is placed on the command, not the handler — AuthorizationBehavior
// reads attributes from TRequest at runtime (§18).
[RequiresRole("OrderManager")]
public record CreateOrderCommand(
    string CustomerId,
    IEnumerable<CreateOrderCommand.Item> Items) : IRequest<Guid>
{
    public record Item(string Sku, int Quantity, decimal UnitPrice);
}

// /Features/OrderProcessing/Application/CreateOrderHandler.cs
//
// Authorization and validation are handled by pipeline behaviors (§18) — this handler
// contains only domain logic. AuthorizationBehavior enforces [RequiresRole("OrderManager")]
// from the command type and ValidationBehavior runs CreateOrderValidator before this method is called.
public class CreateOrderHandler : IRequestHandler<CreateOrderCommand, Guid>
{
    private readonly IOrderRepository _repository;
    private readonly IEventPublisher _publisher;

    public CreateOrderHandler(IOrderRepository repository, IEventPublisher publisher)
    {
        _repository = repository;
        _publisher = publisher;
    }

    public async Task<Guid> Handle(CreateOrderCommand command, CancellationToken ct)
    {
        var items = command.Items.Select(i =>
            new OrderItem(i.Sku, i.Quantity, i.UnitPrice));

        var order = Order.Create(command.CustomerId, items);

        await _repository.AddAsync(order, ct);

        await _publisher.PublishAsync(new OrderCreatedEvent(
            order.Id,
            order.CustomerId,
            order.Total,
            order.CreatedAt));

        return order.Id;
    }
}
```

---

## Step 4 — Shared Contract (Published Event)

This event lives in `/Shared/Contracts/Events` — not inside the capsule. It was proposed via Contract Agent and merged before the handler was written.

```csharp
// /Shared/Contracts/Events/OrderCreatedEvent.cs

/// <summary>
/// Published by: OrderProcessing
/// Consumed by: BillingEngine, NotificationService, ReportingAnalytics
/// </summary>
public record OrderCreatedEvent(
    Guid OrderId,
    string CustomerId,
    decimal Total,
    DateTimeOffset OccurredAt);
```

---

## Step 5 — Validation

Validators use FluentValidation's `AbstractValidator<T>`. The `ValidationBehavior` pipeline behavior (§18) auto-discovers all validators implementing `IValidator<TRequest>` — capsule code never calls `.Validate()` directly.

```csharp
// /Features/OrderProcessing/Validation/CreateOrderValidator.cs
public class CreateOrderValidator : AbstractValidator<CreateOrderCommand>
{
    public CreateOrderValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("CustomerId is required");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Order must contain at least one item");

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.Quantity)
                .GreaterThan(0).WithMessage("Quantity must be greater than zero");
            item.RuleFor(i => i.UnitPrice)
                .GreaterThan(0).WithMessage("UnitPrice must be greater than zero");
        });
    }
}
```
```

---

## Step 6 — API Endpoint

Endpoints delegate to MediatR via `IMediator.Send()` — never by injecting the handler directly. This ensures every request passes through the full pipeline (authorization → validation → logging → handler body). An endpoint that injects a handler class directly would silently bypass all pipeline behaviors.

```csharp
// /Features/OrderProcessing/Api/OrderEndpoints.cs
public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/orders");

        group.MapPost("/", async (
            [FromBody] CreateOrderRequest request,
            IMediator mediator,
            CancellationToken ct) =>
        {
            var command = new CreateOrderCommand(
                request.CustomerId,
                request.Items.Select(i =>
                    new CreateOrderCommand.Item(i.Sku, i.Quantity, i.UnitPrice)));

            var orderId = await mediator.Send(command, ct);
            return Results.Created($"/orders/{orderId}", new { orderId });
        });

        return app;
    }
}

public record CreateOrderRequest(
    string CustomerId,
    IEnumerable<CreateOrderRequest.Item> Items)
{
    public record Item(string Sku, int Quantity, decimal UnitPrice);
}
```

---

## Step 7 — Data Layer

```csharp
// /Features/OrderProcessing/Data/OrderRepository.cs
public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _db;

    public OrderRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(Order order, CancellationToken ct)
    {
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken ct)
        => await _db.Orders.FindAsync(new object[] { id }, ct);
}
```

```sql
-- /Features/OrderProcessing/Data/Migrations/0001_CreateOrdersTable.sql
CREATE TABLE orders (
    id UUID PRIMARY KEY,
    customer_id TEXT NOT NULL,
    status TEXT NOT NULL DEFAULT 'Pending',
    created_at TIMESTAMPTZ NOT NULL
);

CREATE TABLE order_items (
    id UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    order_id UUID NOT NULL REFERENCES orders(id),
    sku TEXT NOT NULL,
    quantity INT NOT NULL,
    unit_price NUMERIC(10,2) NOT NULL
);
```

---

## Step 8 — CapsuleRegistration

The host application calls this one method. It knows nothing else about `OrderProcessing`.

```csharp
// /Features/OrderProcessing/CapsuleRegistration.cs
public static class OrderProcessingCapsule
{
    // Manifest replaces the doc comment — machine-readable, always accurate (§6).
    public static CapsuleManifest Manifest => new(
        Name: "OrderProcessing",
        Status: CapsuleStatus.Active,
        HttpRoutes: ["POST /orders", "GET /orders/{id}"],
        PublishedEvents: [typeof(OrderCreatedEvent)],
        ConsumedEvents: []);

    public static IServiceCollection AddOrderProcessing(
        this IServiceCollection services,
        IConfiguration config)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return services;

        services.AddScoped<IOrderRepository, OrderRepository>();
        // Validators are auto-discovered by FluentValidation (§18 ValidationBehavior)
        services.AddValidatorsFromAssemblyContaining<CreateOrderValidator>();
        // MediatR handlers are auto-discovered via RegisterServicesFromAssembly in Program.cs
        services.AddSingleton(Manifest);   // registered for /capsules discovery endpoint
        return services;
    }

    public static IEndpointRouteBuilder MapOrderProcessing(
        this IEndpointRouteBuilder app)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return app;

        app.MapOrderEndpoints();
        return app;
    }
}
```

```csharp
// Program.cs (host application — the only place OrderProcessing is referenced by name)
builder.Services.AddOrderProcessing(builder.Configuration);
// ...
app.MapOrderProcessing();
```

---

## Step 9 — Tests

```csharp
// /Features/OrderProcessing/Tests/CreateOrderHandlerTests.cs
//
// Handler tests cover domain logic only. Authorization is tested at the behavior level
// (AuthorizationBehaviorTests in Shared) — handler constructors do not take ICurrentUser
// because the handler delegates auth to the pipeline.
public class CreateOrderHandlerTests
{
    [Fact]
    public async Task Handle_ValidCommand_PublishesOrderCreatedEvent()
    {
        var repository = Substitute.For<IOrderRepository>();
        var publisher = Substitute.For<IEventPublisher>();

        var handler = new CreateOrderHandler(repository, publisher);

        var command = new CreateOrderCommand("customer-1",
        [
            new("SKU-001", 2, 49.99m)
        ]);

        await handler.Handle(command, CancellationToken.None);

        await publisher.Received(1).PublishAsync(
            Arg.Is<OrderCreatedEvent>(e =>
                e.CustomerId == "customer-1" &&
                e.Total == 99.98m),
            Arg.Any<CancellationToken>());
    }
}
```

---

## What BillingEngine Does With This

`BillingEngine` is a separate capsule in a separate session. It never imports `OrderProcessing`. It declares `OrderCreatedEvent` as a consumed event in its manifest, registers its own handler, and maintains its own local read model — all inside its own `CapsuleRegistration`.

### BillingEngine Manifest and Registration

```csharp
// /Features/BillingEngine/CapsuleRegistration.cs
public static class BillingEngineCapsule
{
    public static CapsuleManifest Manifest => new(
        Name: "BillingEngine",
        Status: CapsuleStatus.Active,
        HttpRoutes: ["GET /billing/charges"],
        PublishedEvents: [typeof(PaymentSucceededEvent), typeof(PaymentFailedEvent)],
        ConsumedEvents: [typeof(OrderCreatedEvent)]);

    public static IServiceCollection AddBillingEngine(
        this IServiceCollection services,
        IConfiguration config)
    {
        // internal wiring
        services.AddScoped<IChargeRepository, ChargeRepository>();
        services.AddScoped<IBillingReadStore, BillingReadStore>();

        // event handlers — owned and registered by this capsule (§7b)
        services.AddScoped<IEventHandler<OrderCreatedEvent>, HandleOrderCreatedHandler>();
        services.AddScoped<IEventHandler<OrderCreatedEvent>, ProjectOrderForBillingHandler>();

        services.AddSingleton(Manifest);
        return services;
    }
}
```

### BillingEngine Event Handler (Write Side)

```csharp
// /Features/BillingEngine/Application/HandleOrderCreatedHandler.cs
public class HandleOrderCreatedHandler : IEventHandler<OrderCreatedEvent>
{
    private readonly IChargeRepository _charges;

    public HandleOrderCreatedHandler(IChargeRepository charges) => _charges = charges;

    public async Task Handle(OrderCreatedEvent evt, CancellationToken ct)
    {
        // Charge the customer for evt.Total.
        // This handler is idempotent — duplicate events produce no duplicate charges.
        if (await _charges.ExistsForOrderAsync(evt.OrderId, ct)) return;

        await _charges.CreateAsync(new Charge(evt.OrderId, evt.CustomerId, evt.Total), ct);
    }
}
```

### BillingEngine Local Read Model (Read Side)

```csharp
// /Features/BillingEngine/Application/ProjectOrderForBillingHandler.cs
// Builds a local read model so BillingEngine queries never touch OrderProcessing's tables (§7).
public class ProjectOrderForBillingHandler : IEventHandler<OrderCreatedEvent>
{
    private readonly IBillingReadStore _store;

    public ProjectOrderForBillingHandler(IBillingReadStore store) => _store = store;

    public async Task Handle(OrderCreatedEvent evt, CancellationToken ct)
    {
        await _store.UpsertOrderSummaryAsync(new OrderSummaryForBilling
        {
            OrderId = evt.OrderId,
            CustomerId = evt.CustomerId,
            Total = evt.Total
        }, ct);
    }
}

// /Features/BillingEngine/Domain/OrderSummaryForBilling.cs
public class OrderSummaryForBilling
{
    public Guid OrderId { get; set; }
    public string CustomerId { get; set; } = default!;
    public decimal Total { get; set; }
}
```

This is the architecture working: two capsules, zero coupling, one published event. `OrderProcessing` has no knowledge that either handler exists. `BillingEngine` declares exactly what it consumes via its manifest, making the dependency visible to the host and to tooling without introducing a code-level import.

---

## Summary of Boundary Rules Applied

| Rule | Where applied |
|---|---|
| No cross-capsule imports | `OrderProcessing` never references `BillingEngine` |
| Capsule-local contracts stay local | `IOrderRepository` lives in `/Features/OrderProcessing/Contracts` |
| Cross-capsule signals go through `/Shared/Contracts` | `OrderCreatedEvent` lives in `/Shared/Contracts/Events` |
| Authorization via pipeline behavior (§18) | `[RequiresRole]` attribute on command type; `AuthorizationBehavior` enforces it |
| Validation via pipeline behavior (§18) | `CreateOrderValidator` auto-discovered by `ValidationBehavior` |
| Schema migrations owned by capsule | `0001_CreateOrdersTable.sql` lives in `OrderProcessing/Data/Migrations` |
| Host knows capsule exists, not internals | `Program.cs` calls `AddOrderProcessing()` only |
| Public surface declared in manifest (§6) | `OrderProcessingCapsule.Manifest` lists routes, events |
| Event consumers declared in consumer's manifest (§7b) | `BillingEngineCapsule.Manifest.ConsumedEvents` lists `OrderCreatedEvent` |
| Local read model keeps capsules decoupled (§7) | `BillingEngine` owns `OrderSummaryForBilling`; never queries `orders` table |
