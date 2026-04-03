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
public record CreateOrderCommand(
    string CustomerId,
    IEnumerable<CreateOrderCommand.Item> Items)
{
    public record Item(string Sku, int Quantity, decimal UnitPrice);
}

// /Features/OrderProcessing/Application/CreateOrderHandler.cs
public class CreateOrderHandler
{
    private readonly IOrderRepository _repository;
    private readonly IEventPublisher _publisher;
    private readonly ICurrentUser _currentUser;

    public CreateOrderHandler(
        IOrderRepository repository,
        IEventPublisher publisher,
        ICurrentUser currentUser)
    {
        _repository = repository;
        _publisher = publisher;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateOrderCommand command, CancellationToken ct)
    {
        // Authorization: only OrderManagers may create orders
        if (!_currentUser.IsInRole("OrderManager"))
            throw new ForbiddenException();

        var items = command.Items.Select(i =>
            new OrderItem(i.Sku, i.Quantity, i.UnitPrice));

        var order = Order.Create(command.CustomerId, items);

        await _repository.AddAsync(order, ct);

        // Signal to other capsules — no direct coupling
        await _publisher.Publish(new OrderCreatedEvent(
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

```csharp
// /Features/OrderProcessing/Validation/CreateOrderValidator.cs
public class CreateOrderValidator
{
    public ValidationResult Validate(CreateOrderCommand command)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(command.CustomerId))
            errors.Add("CustomerId is required");

        if (!command.Items.Any())
            errors.Add("Order must contain at least one item");

        foreach (var item in command.Items)
        {
            if (item.Quantity <= 0)
                errors.Add($"Item {item.Sku}: Quantity must be greater than zero");
            if (item.UnitPrice <= 0)
                errors.Add($"Item {item.Sku}: UnitPrice must be greater than zero");
        }

        return errors.Any()
            ? ValidationResult.Failure(errors)
            : ValidationResult.Success();
    }
}
```

---

## Step 6 — API Endpoint

```csharp
// /Features/OrderProcessing/Api/OrderEndpoints.cs
public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/orders", async (
            CreateOrderRequest request,
            CreateOrderHandler handler,
            CreateOrderValidator validator,
            CancellationToken ct) =>
        {
            var command = new CreateOrderCommand(
                request.CustomerId,
                request.Items.Select(i =>
                    new CreateOrderCommand.Item(i.Sku, i.Quantity, i.UnitPrice)));

            var validation = validator.Validate(command);
            if (!validation.IsValid)
                return Results.ValidationProblem(validation.Errors);

            var orderId = await handler.Handle(command, ct);
            return Results.Created($"/orders/{orderId}", new { orderId });
        })
        .RequireAuthorization();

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

/// <summary>
/// OrderProcessing capsule.
///
/// Public surface:
///   HTTP:   POST /orders, GET /orders/{id}
///   Events: OrderCreatedEvent (publishes)
/// </summary>
public static class OrderProcessingCapsule
{
    public static IServiceCollection AddOrderProcessing(
        this IServiceCollection services,
        IConfiguration config)
    {
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<CreateOrderHandler>();
        services.AddScoped<CreateOrderValidator>();
        return services;
    }

    public static IEndpointRouteBuilder MapOrderProcessing(
        this IEndpointRouteBuilder app)
    {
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
public class CreateOrderHandlerTests
{
    [Fact]
    public async Task Handle_ValidCommand_PublishesOrderCreatedEvent()
    {
        var repository = Substitute.For<IOrderRepository>();
        var publisher = Substitute.For<IEventPublisher>();
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.IsInRole("OrderManager").Returns(true);

        var handler = new CreateOrderHandler(repository, publisher, currentUser);

        var command = new CreateOrderCommand("customer-1",
        [
            new("SKU-001", 2, 49.99m)
        ]);

        await handler.Handle(command, CancellationToken.None);

        await publisher.Received(1).Publish(
            Arg.Is<OrderCreatedEvent>(e =>
                e.CustomerId == "customer-1" &&
                e.Total == 99.98m));
    }

    [Fact]
    public async Task Handle_NonOrderManager_ThrowsForbidden()
    {
        var currentUser = Substitute.For<ICurrentUser>();
        currentUser.IsInRole("OrderManager").Returns(false);

        var handler = new CreateOrderHandler(
            Substitute.For<IOrderRepository>(),
            Substitute.For<IEventPublisher>(),
            currentUser);

        await Assert.ThrowsAsync<ForbiddenException>(() =>
            handler.Handle(
                new CreateOrderCommand("customer-1", [new("SKU-001", 1, 10m)]),
                CancellationToken.None));
    }
}
```

---

## What BillingEngine Does With This

`BillingEngine` is a separate capsule in a separate session. It never imports `OrderProcessing`. It registers a handler for `OrderCreatedEvent`:

```csharp
// /Features/BillingEngine/Application/HandleOrderCreatedHandler.cs
public class HandleOrderCreatedHandler : IEventHandler<OrderCreatedEvent>
{
    public async Task Handle(OrderCreatedEvent evt, CancellationToken ct)
    {
        // Charge the customer for evt.Total
        // OrderProcessing has no knowledge this handler exists
    }
}
```

This is the architecture working: two capsules, zero coupling, one published event.

---

## Summary of Boundary Rules Applied

| Rule | Where applied |
|---|---|
| No cross-capsule imports | `OrderProcessing` never references `BillingEngine` |
| Capsule-local contracts stay local | `IOrderRepository` lives in `/Features/OrderProcessing/Contracts` |
| Cross-capsule signals go through `/Shared/Contracts` | `OrderCreatedEvent` lives in `/Shared/Contracts/Events` |
| Authorization in application layer | `CreateOrderHandler` checks `ICurrentUser.IsInRole` |
| Schema migrations owned by capsule | `0001_CreateOrdersTable.sql` lives in `OrderProcessing/Data/Migrations` |
| Host knows capsule exists, not internals | `Program.cs` calls `AddOrderProcessing()` only |
