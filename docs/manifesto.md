# CAPSULE Architecture Manifesto

**Composable AI-Driven Platform Using Layered Encapsulation**

---

## 1. Purpose

CAPSULE exists to enable **fast, safe, AI-accelerated development** without increasing system fragility.

We build modern SaaS platforms that manage Orders, Inventory, Billing, Notifications, Analytics, and User Onboarding.

Our goals are to:
- Maximize delivery velocity
- Minimize regression risk
- Contain failures to individual features
- Enable confident AI-assisted coding
- Preserve long-term maintainability

Every architectural decision must support these outcomes.

---

## 2. Core Philosophy

> **Local change must have local impact.**

When modifying `OrderValidation`, we should not break `BillingEngine`. When updating `ShipmentTracking`, we should not regress `UserOnboarding`.

We prioritize:
- **Isolation over reuse**
- **Contracts over inheritance**
- **Composition over hierarchy**
- **Stability over cleverness**
- **Explicit boundaries over implicit coupling**

Duplication is acceptable. Hidden dependencies are not.

---

## 3. Feature Capsules

All functionality is organized into **Feature Capsules**.

A Feature Capsule is a self-contained unit that owns its:
- API / Endpoints
- Application Logic
- Validation Rules
- Data Access
- UI Components (if applicable)
- Tests

Each capsule is responsible for a single business capability.

**Example Capsules:** OrderProcessing, OrderValidation, InventoryManagement, ShipmentTracking, BillingEngine, SubscriptionManagement, NotificationService, FraudDetection, ReportingAnalytics, UserOnboarding.

---

## 4. Folder Standard

All features live under `/Features`.

> **Stack Note:** The folder structure and examples below use C# and .NET conventions, but CAPSULE is stack-agnostic. The same boundaries, naming conventions, and capsule registration pattern apply equally in TypeScript/Node.js, Python, Go, or any other runtime. Substitute `.cs` for `.ts`, `IServiceCollection` for your DI container, and `using` for `import` — the architecture is identical. What matters is the boundary, not the language.

```
/Features
  /OrderProcessing
    /Api
      OrderController.cs
      OrderEndpoints.cs
    /Application
      CreateOrderCommand.cs
      CreateOrderHandler.cs
      GetOrderQuery.cs
      GetOrderHandler.cs
    /Domain
      Order.cs
      OrderStatus.cs
      OrderItem.cs
    /Validation
      CreateOrderValidator.cs
    /Data
      OrderRepository.cs
      OrderQueries.cs
    /Contracts
      IOrderRepository.cs
      OrderCreatedEvent.cs
    /Tests
      CreateOrderHandlerTests.cs
      OrderValidatorTests.cs
    CapsuleRegistration.cs
```

Each capsule is **self-registering**. The host application does not know about individual capsule internals — it only calls `capsule.Register()`.

---

## 5. Capsule Boundaries

Capsules **do not reference each other directly**.

Cross-capsule communication happens exclusively through:
- **Contracts** — shared interface or event definitions living in `/Shared/Contracts`
- **Events** — published to an in-process or distributed event bus
- **Shared Services** — thin, stable abstractions for infrastructure concerns

```
/Shared
  /Contracts
    Events/
      OrderCreatedEvent.cs
      PaymentFailedEvent.cs
    Interfaces/
      INotificationService.cs
      ICurrentUser.cs
  /Infrastructure
    Messaging/
    Storage/
    Auth/
  /Kernel
    Result.cs
    PagedList.cs
    Guard.cs
```

**The rule:** if you need to add a `using Features.BillingEngine` inside `Features.OrderProcessing`, you have a boundary violation. Treat this as a compile-time or linting error.

### Capsule-Local Contracts vs Shared Contracts

The folder structure shows two places for contract-like files — a capsule-local `/Contracts` folder and the global `/Shared/Contracts`. They serve distinct purposes:

**Capsule-local `/Contracts`** — interfaces and abstractions that are *internal implementation contracts* within the capsule. They exist so the capsule's own application layer can depend on an abstraction rather than a concrete class. Nothing outside the capsule should ever reference these.

Examples of what belongs here:
- `IOrderRepository.cs` — the repository interface implemented and consumed entirely within `OrderProcessing`
- `IOrderValidator.cs` — an internal validation abstraction used only within the capsule

**`/Shared/Contracts`** — events and interfaces that *cross capsule boundaries*. These are the seams through which capsules communicate. They are owned at the system level, versioned explicitly, and changes to them require Contract Agent review.

Examples of what belongs here:
- `OrderCreatedEvent.cs` — published by `OrderProcessing`, consumed by `BillingEngine` and others
- `INotificationService.cs` — an interface implemented by `NotificationService`, consumed by any capsule that needs to send notifications

**The decision rule:** if no other capsule will ever reference it, it stays local. The moment another capsule needs to see it — even read-only — it moves to `/Shared/Contracts` and goes through Contract Agent review.

### Ownership Table

| What it is | Where it lives | Owner |
|---|---|---|
| Repository interface | Capsule-local `/Contracts` | Capsule |
| Internal validator interface | Capsule-local `/Contracts` | Capsule |
| Domain event (cross-capsule) | `/Shared/Contracts/Events` | System (Contract Agent) |
| Read interface consumed by another capsule | `/Shared/Contracts/Interfaces` | System (Contract Agent) |
| Ambient host service (auth, logging, user context) | `/Shared/Contracts/Interfaces` | Host / Infrastructure |

### The IXxxContext Anti-Pattern

A common drift is creating context interfaces in `/Shared/Contracts` that are really capsule-owned read surfaces masquerading as ambient services:

```csharp
// BAD — IAccountContext in Shared/Contracts is a capsule leaking its internals
public interface IAccountContext
{
    Task<string?> GetAccountNameAsync(Guid accountId);
    Task<bool> AccountExistsAsync(Guid accountId);
}
```

`IAccountContext` is not ambient infrastructure — it is `AccountManagement`'s data, accessed by name. As more capsules need more fields, this interface grows and becomes a dumping ground that couples everything.

**The correct resolution:** replace it with a named, purposeful reader interface that makes the data ownership explicit:

```csharp
// GOOD — named reader interface in Shared/Contracts/Interfaces, implemented by AccountManagement
public interface IAccountSummaryReader
{
    Task<AccountSummary?> GetByIdAsync(Guid accountId);
}

public record AccountSummary(Guid Id, string Name, bool IsActive);
```

`AccountManagement` implements and registers `IAccountSummaryReader`. Any capsule that needs fresh account data declares a dependency on `IAccountSummaryReader`, not on `IAccountContext`. Each new data need gets a new purpose-built interface — not a growing omnibus context.

> **The rule:** `/Shared/Contracts` contains only two categories — (1) events that any capsule may publish or consume, and (2) interfaces the host provides to all capsules as ambient services (e.g., `ICurrentUser`, `IEventPublisher`). Capsule-owned data never enters `/Shared/Contracts` as a context object. It enters only as a named, versioned reader interface with explicit ownership.

---

## 6. The Capsule Contract

Every capsule exposes a deliberate **public surface** and keeps everything else internal. A capsule's public surface has three parts:

**1. DI Registration** — the single entry point the host application uses to wire up the capsule. It registers internal dependencies and exposes nothing about how they are implemented.

```csharp
// CapsuleRegistration.cs — the only public entry point for dependency wiring
public static class OrderProcessingCapsule
{
    public static IServiceCollection AddOrderProcessing(
        this IServiceCollection services,
        IConfiguration config)
    {
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<CreateOrderHandler>();
        // ... internal wiring only
        return services;
    }
}
```

External callers know the capsule exists. They do not know how it works.

**2. HTTP Endpoints** — any routes or controllers the capsule owns. These are registered by `CapsuleRegistration` and are the capsule's public-facing API. Route prefixes should clearly reflect the capsule's domain (e.g. `/orders/`, `/billing/`). The host application routes to them without knowing their internal implementation.

**3. Published Events** — the events the capsule publishes to `/Shared/Contracts/Events`. These are the capsule's public output — the signals it emits when its internal state changes. Every event a capsule may publish should be declared explicitly in its `CapsuleRegistration` documentation comment or a `README` in the capsule folder, so consumers know what to subscribe to.

Together these three form the complete contract. If something is not a registered dependency, a declared endpoint, or a published event — it is internal and must not be referenced from outside the capsule.

### The Capsule Manifest

A comment in `CapsuleRegistration.cs` describing the public surface is invisible to tooling, to the host, and to other engineers. As the system grows, these comments drift from reality.

CAPSULE replaces the comment with a **manifest object** — a structured, machine-readable declaration of what the capsule exposes. Every capsule's `CapsuleRegistration` returns a `CapsuleManifest`:

```csharp
// In /Shared/Contracts
public enum CapsuleStatus { Active, Stub, Disabled }

public record CapsuleManifest(
    string Name,
    CapsuleStatus Status,
    IReadOnlyList<string> HttpRoutes,
    IReadOnlyList<Type> PublishedEvents,
    IReadOnlyList<Type> ConsumedEvents);
```

`CapsuleStatus` is described fully in §19. Including it here ensures every manifest is lifecycle-aware from day one.

```csharp
// /Features/OrderProcessing/CapsuleRegistration.cs
public static class OrderProcessingCapsule
{
    public static CapsuleManifest Manifest => new(
        Name: "OrderProcessing",
        Status: CapsuleStatus.Active,
        HttpRoutes: ["POST /orders", "GET /orders/{id}"],
        PublishedEvents: [typeof(OrderCreatedEvent)],
        ConsumedEvents: [typeof(PaymentSucceededEvent), typeof(PaymentFailedEvent)]);

    public static IServiceCollection AddOrderProcessing(
        this IServiceCollection services,
        IConfiguration config)
    {
        // internal wiring ...
        services.AddSingleton(Manifest);  // register manifest for host discovery
        return services;
    }
}
```

The host collects all registered manifests and can surface them via a `/capsules` health or discovery endpoint:

```csharp
// Program.cs
app.MapGet("/capsules", (IEnumerable<CapsuleManifest> manifests) => Results.Ok(manifests));
```

This gives the host, tooling, and the Architect Agent a live, accurate view of the system's public surface — not a comment that may have drifted.

> **The rule:** every capsule's `CapsuleRegistration` must declare a `Manifest` property. A capsule with no declared manifest has an unverified public surface. The Bootstrap Agent (Tier 1b) scaffolds the manifest at capsule creation time. The Architect Agent may diff manifests between commits to detect undeclared surface additions.

---

## 7. Event-Driven Cross-Capsule Communication

When `OrderProcessing` completes an order, it does not call `BillingEngine.Charge()`. It publishes:

```csharp
await _publisher.PublishAsync(new OrderCreatedEvent(orderId, customerId, total));
```

`BillingEngine` listens for `OrderCreatedEvent` and handles it independently. Neither capsule knows the other exists. Both can evolve, fail, or be replaced in isolation.

This is the **primary mechanism** for keeping delivery velocity high — teams or AI agents working on `BillingEngine` have zero blast radius on `OrderProcessing`.

### Handling Synchronous Cross-Capsule Reads

Events solve write-side communication well, but a real question arises on the read side: *What if `BillingEngine` needs to read current order state — not just react to it?*

CAPSULE defines three acceptable patterns for this, in order of preference:

**Decision tree — choose the right pattern:**

```
Does the consuming capsule need the data right now (synchronous read)?
├─► NO  → Use Pattern 1: project a local read model via events
└─► YES → Is eventual consistency acceptable (staleness of milliseconds)?
           ├─► YES → Use Pattern 1 anyway (preferred)
           └─► NO  → Is this a one-capsule read or a multi-capsule aggregation?
                      ├─► One capsule      → Use Pattern 2: shared contract interface
                      └─► Multi-capsule    → Use Pattern 3: dedicated query capsule
```

**1. Project into a local read model (preferred)**

Each capsule maintains its own denormalized view of data it needs from other capsules. `BillingEngine` subscribes to `OrderCreatedEvent` and `OrderUpdatedEvent`, and persists only the fields it needs into its own read store. It never queries `OrderProcessing`'s database directly.

```csharp
// Inside BillingEngine — its own local projection
public class OrderSummaryForBilling
{
    public Guid OrderId { get; set; }
    public decimal Total { get; set; }
    public string CustomerId { get; set; }
}
```

The event handler that builds this projection lives in `BillingEngine`'s `/Application` folder:

```csharp
// /Features/BillingEngine/Application/ProjectOrderForBillingHandler.cs
public class ProjectOrderForBillingHandler : IEventHandler<OrderCreatedEvent>
{
    private readonly IBillingReadStore _store;

    public ProjectOrderForBillingHandler(IBillingReadStore store) => _store = store;

    public async Task Handle(OrderCreatedEvent evt, CancellationToken ct)
    {
        await _store.UpsertOrderSummaryAsync(new OrderSummaryForBilling
        {
            OrderId = evt.OrderId,
            Total = evt.Total,
            CustomerId = evt.CustomerId
        }, ct);
    }
}
```

This keeps capsules fully decoupled. The tradeoff is eventual consistency — the billing read model may lag by milliseconds. For most SaaS workflows, this is acceptable.

This handler is registered in `BillingEngine`'s own `CapsuleRegistration` — not in the host, not in `OrderProcessing`. `OrderProcessing` has no knowledge that this handler exists.

**2. Query via a shared contract interface (when freshness is required)**

If the consuming capsule genuinely requires fresh, consistent data (e.g., fraud checks before payment), it may query through a contract interface defined in `/Shared/Contracts/Interfaces`:

```csharp
// In /Shared/Contracts/Interfaces
public interface IOrderSummaryReader
{
    Task<OrderSummary?> GetByIdAsync(Guid orderId);
}

// Implemented inside OrderProcessing, registered by its CapsuleRegistration
```

The consuming capsule depends only on the interface, never on the concrete implementation. The interface is owned and versioned like any other contract.

**3. Dedicated Query Capsule (for complex reporting)**

When multiple capsules need to join or aggregate data for reporting, extract a dedicated `ReportingAnalytics` capsule that subscribes to all relevant events and owns a purpose-built read model. This capsule has no write responsibilities — its only job is to serve queries.

> **The rule:** A capsule may never import or directly query another capsule's data layer. If you need cross-capsule data, choose one of the three patterns above. Direct database access across capsule boundaries is treated as a boundary violation equal in severity to a direct code reference.

---

## 7b. Event Consumer Pattern

Publishing events (§7) is one half of the contract. This section defines the other half: who consumes an event, where that handler lives, how it is registered, and what happens when it fails.

### Where Event Handlers Live

An event handler belongs to the **consuming capsule**, under its own `/Application` folder. The handler file name follows the convention `Handle<EventName>Handler.cs`:

```
/Features/BillingEngine
  /Application
    HandleOrderCreatedHandler.cs      ← consumes OrderCreatedEvent
    ProjectOrderForBillingHandler.cs  ← projects OrderCreatedEvent to local read model
```

No capsule may declare a handler for an event it does not "care about" in a business sense. If a handler exists, there is a business reason for it, and it belongs in the capsule that owns that reason.

### Handler Registration

Each capsule registers its own event handlers inside its `CapsuleRegistration`. The host does not scan for or manually register individual handlers:

```csharp
// /Features/BillingEngine/CapsuleRegistration.cs
public static IServiceCollection AddBillingEngine(
    this IServiceCollection services,
    IConfiguration config)
{
    // internal wiring
    services.AddScoped<IChargeRepository, ChargeRepository>();
    services.AddScoped<IBillingReadStore, BillingReadStore>();

    // event handlers — registered by the capsule that owns them
    services.AddScoped<IEventHandler<OrderCreatedEvent>, HandleOrderCreatedHandler>();
    services.AddScoped<IEventHandler<OrderCreatedEvent>, ProjectOrderForBillingHandler>();

    return services;
}
```

The host's event dispatcher resolves all registered `IEventHandler<TEvent>` implementations for a given event type and invokes them. It does not need to know which capsules registered which handlers.

### Transactional Semantics

CAPSULE draws a hard line between two delivery modes, and capsule authors must know which one they are in:

| Mode | Semantics | When to use |
|---|---|---|
| **In-process (synchronous)** | Handler runs in the same thread, same Unit of Work as the publisher. If the handler throws, the whole transaction rolls back — including the publisher's write. | Only when the handler's outcome is part of the same transaction boundary (rare). |
| **In-process (fire-and-forget)** | Handler runs after the publisher's transaction commits. Handler failure does not roll back the publisher's write. Events may be lost if the process crashes between commit and handler execution. | Most in-process event use cases. Simple, low-risk. |
| **Outbox / distributed** | Publisher writes the event to an outbox table in the same transaction. A relay process delivers it. Handler runs in a separate transaction. At-least-once delivery. | When reliability > simplicity, or when crossing process boundaries. |

> **The default in CAPSULE is fire-and-forget in-process.** `InProcessEventPublisher` dispatches handlers after the publisher's `SaveChanges` call. If the handler throws, the event is logged and dropped — the originating write is not rolled back.

If a capsule requires guaranteed delivery (e.g., billing must always receive payment events), it should declare this requirement explicitly and the Architect Agent will evaluate whether an outbox is warranted.

### Failure Semantics

- **Handler failure does not roll back the publisher's transaction.** The order was created; the billing handler failing does not un-create the order.
- **Handlers must be idempotent.** With at-least-once delivery (outbox mode), a handler may be called more than once for the same event. Handlers must handle this gracefully — typically by checking whether the operation has already been applied before executing.
- **A handler that consistently fails should produce a dead-letter entry**, not silent data loss. `/Shared/Infrastructure/Messaging` owns the dead-letter mechanism. Capsule handlers do not implement their own retry logic.

---

## 8. AI Coding Guidelines within CAPSULE

CAPSULE becomes more than just an architecture — it becomes an **AI collaboration protocol**.

**What you tell the AI:**

> "You are working inside the `OrderProcessing` capsule only. Do not reference or modify any other capsule. If you need to communicate with another capsule, define an event in `/Shared/Contracts/Events` and publish it. Do not introduce new dependencies outside this folder."

**What CAPSULE guarantees the AI:**
- A small, bounded context window (the AI sees one capsule, not the whole system)
- Clear conventions to follow with no ambiguity about where things go
- Explicit contracts for cross-boundary work so the AI cannot accidentally couple things

**The AI Regression Rule:**

> An AI-generated change that touches files in more than one capsule folder requires human review before merge.

This single rule dramatically reduces AI-introduced coupling while preserving velocity inside capsule boundaries.

---

## 9. When to Split a Capsule

A capsule should be split when:
- It owns more than one **business reason to change**
- Its test suite takes meaningfully longer than peer capsules
- Two developers (or two AI sessions) are regularly conflicting on the same files
- A single handler is importing more than 3–4 domain objects

Split by **business sub-capability**, never by technical layer. `OrderValidation` splitting from `OrderProcessing` is correct. Splitting `OrderProcessing` into `OrderControllers` and `OrderServices` is an anti-pattern.

---

## 10. What CAPSULE Is Not

**Not microservices.** All capsules live in the same deployable unit initially. The architecture makes future extraction possible, but that is not the goal. The goal is cognitive and change isolation, not deployment isolation.

**Not DDD.** It borrows the language of bounded contexts but does not require aggregates, domain events as a purist would define them, or tactical DDD patterns. Use what helps, discard what doesn't.

**Not a framework.** It is a set of conventions enforced by discipline, folder structure, and optionally by Roslyn analyzers or architecture tests (ArchUnit-style).

For a detailed comparison against Clean Architecture and Vertical Slice Architecture, see [comparisons.md](./comparisons.md).

---

## 11. Testing Strategy

CAPSULE's isolation model maps cleanly to a three-tier test strategy.

**Unit Tests** live inside the capsule's `/Tests` folder and cover handlers, validators, and domain logic in complete isolation. No other capsule, no database, no infrastructure.

**Integration Tests** live in a separate `/Tests.Integration` project and test a capsule end-to-end — from HTTP endpoint through to a real (or in-memory) database. Each capsule's integration tests are independent and can run in parallel.

**Contract Tests** validate that event producers and consumers honor the shared contract defined in `/Shared/Contracts`. If `OrderProcessing` changes the shape of `OrderCreatedEvent`, the contract test suite catches every consumer that would break — before deployment.

The guiding principle: **a test that requires two capsules to be running is a contract test, not a unit test.** Enforce this boundary as strictly as the code boundary.

---

## 12. Versioning and Deprecation

Capsule contracts (events and interfaces in `/Shared/Contracts`) are **append-only by default**.

### The Breaking Change Rule

Adding a new optional field to an event is non-breaking. Any of the following are breaking changes and require a versioned contract:
- Renaming a field
- Removing a field
- Changing a field's type
- Changing the semantics of a field (same name, different meaning)

When a breaking change is needed, introduce a new version rather than modifying the existing one: `OrderCreatedEvent` → `OrderCreatedEventV2`.

### The Deprecation Lifecycle

Follow this four-phase process — no shortcuts:

1. **Introduce** the new versioned event/interface alongside the old one
2. **Dual-publish** — the producer publishes both versions simultaneously during the migration window
3. **Migrate consumers** — each consuming capsule upgrades to the new version independently, on its own schedule
4. **Retire** the old version only after all consumers have confirmed migration

No capsule consumer should be forced to update on the producer's schedule. The producer owns the migration window, not the deadline.

### Versioning HTTP Endpoints

Internal capsule APIs follow the same append-only principle. New endpoint versions are additive. Old versions receive a deprecation header with a sunset date:

```csharp
Response.Headers.Add("Deprecation", "true");
Response.Headers.Add("Sunset", "Sat, 01 Jan 2026 00:00:00 GMT");
```

Old versions are never removed unilaterally. Consumers are notified, given a migration window, and the old version is retired only after the window closes.

### Contract Ownership and Review

Any proposed change to `/Shared/Contracts` — even additive ones — must go through the Contract Agent review process (see §13). Contracts are the most high-leverage and high-risk surface in a CAPSULE system. Treat them with the same rigor as a public API.

### Tooling Recommendations

As the contract surface grows, introduce schema validation tooling:
- **For events:** Use a schema registry (e.g., Confluent Schema Registry, or a simple JSON Schema folder in `/Shared/Contracts/Schemas`) with compatibility checks in CI
- **For interfaces:** Architecture tests (ArchUnit, NetArchTest) that assert no consumer references a deprecated version past its sunset date
- **For endpoints:** Spectral or similar OpenAPI linting rules that enforce versioning conventions

The goal is to make a breaking change **impossible to accidentally ship** — not just documented policy.

---

## 13. AI Agent Roles

Not all AI tasks are equal in blast radius. CAPSULE defines three tiers of AI agency:

**Capsule-Scoped Agent** — the AI is given a single capsule folder as its working context. It may create, modify, or delete files within that folder only. This is the default and safest mode. Suitable for feature development, bug fixes, and refactoring within a business capability.

**Bootstrap Agent (Tier 1b)** — a variant of the Capsule-Scoped Agent used when creating a brand new capsule from scratch. Its blast radius extends slightly beyond a single capsule folder: it also writes one registration call into the host application's startup file. The host startup file is a shared, high-risk surface — the Bootstrap Agent's change to it must be reviewed as carefully as any Contract Agent proposal. This is the only case where a Tier 1-class agent is permitted to touch a file outside its declared capsule folder.

**Contract Agent** — the AI is given the `/Shared/Contracts` folder and asked to propose or evolve event and interface definitions. Changes here are high-impact and require human review. The AI should never publish a contract change — it should propose it as a PR.

**Architect Agent** — the AI has visibility across the full codebase but is restricted to read-only analysis and recommendation. It may produce a migration plan, a capsule split proposal, or a dependency graph. It does not write code in this role.

The tier must be declared in the AI session prompt before coding begins. This is non-negotiable.

For full prompt templates and sequencing guidance, see [agent-tiers.md](./agent-tiers.md).

---

## 14. Database Ownership and Schema Migrations

CAPSULE capsules are co-located in one deployable unit — by default, they also share one database. This creates a risk that schema migrations from one capsule silently affect another. CAPSULE manages this with explicit table ownership rules.

### Table Ownership

Each database table (or collection, or schema) is owned by exactly one capsule. The owning capsule is the only capsule permitted to:
- Create, alter, or drop the table
- Write migration scripts for it
- Write to it directly (non-event writes)

Other capsules may read from a table they do not own **only** through one of the three approved read-side patterns in §7. They must never write to it.

### Migration File Ownership

Migration files live inside the capsule that owns the schema they affect:

```
/Features/OrderProcessing/Data/Migrations/
  0001_CreateOrdersTable.sql
  0002_AddStatusIndex.sql
```

A capsule's migration folder is as much part of its boundary as its handler files. A migration that touches tables from two capsules is a boundary violation and must be split into two separate migrations, applied in sequence.

### Shared Schema Concerns

Occasionally, infrastructure concerns require shared tables (e.g., outbox patterns, audit logs). These live under `/Shared/Infrastructure` and are owned by the infrastructure layer, not by any capsule. Capsules interact with them only through the infrastructure abstractions — never by writing raw SQL against the shared tables.

### Migration Sequencing and Safety

When a capsule split or rename requires renaming a table, treat the schema change as a breaking contract change: introduce a new table, dual-write during the migration window, migrate reads, then deprecate the old table. The same four-phase deprecation lifecycle from §12 applies.

---

## 15. Cross-Capsule Write Coordination (Sagas)

Event-driven communication handles the happy path well. The harder question is: *what happens when a multi-capsule operation fails partway through?*

CAPSULE uses the **Saga pattern** for operations that span more than one capsule. A saga is a sequence of local transactions, each within a single capsule, coordinated by events. If any step fails, compensating events are published to undo the preceding steps.

### Choreography-Based Sagas (Preferred)

Each capsule reacts to events and publishes its own success or failure events. No central coordinator exists.

```
OrderProcessing publishes: OrderPlacedEvent
  └─► InventoryManagement handles it, reserves stock, publishes: StockReservedEvent
        └─► BillingEngine handles it, charges card, publishes: PaymentSucceededEvent | PaymentFailedEvent
              └─► If PaymentFailedEvent: InventoryManagement handles it, releases reservation
              └─► If PaymentSucceededEvent: OrderProcessing handles it, confirms order
```

This keeps each capsule fully decoupled. The tradeoff is that the overall saga flow is harder to visualize — it is implicit in the event subscriptions.

### Orchestration-Based Sagas (When Visibility is Required)

For complex, long-running sagas where observability or explicit state tracking is required, extract a dedicated saga capsule (e.g., `OrderFulfillmentSaga`). This capsule:
- Has its own state (a saga instance per operation)
- Commands other capsules by publishing events they subscribe to
- Handles compensating events when steps fail
- Does not contain any business logic — only coordination logic

The saga capsule itself remains a CAPSULE-compliant capsule. It communicates with peers exclusively through `/Shared/Contracts` events.

### The Compensation Rule

Every event that triggers a state change must have a compensating event pair defined at the same time. If `StockReservedEvent` is defined, `StockReleasedEvent` must also be defined. Compensation is not an afterthought — it is part of the contract.

---

## 16. Authorization

Authorization in a CAPSULE system is a shared infrastructure concern, not a capsule-specific one. The current user context — identity, tenant, and roles — is provided through `/Shared/Contracts/Interfaces` and injected into each capsule's handlers by the DI container.

### The ICurrentUser Contract

```csharp
// In /Shared/Contracts/Interfaces
public interface ICurrentUser
{
    string UserId { get; }
    string TenantId { get; }
    IReadOnlyList<string> Roles { get; }
    bool IsInRole(string role);
}
```

Each capsule's handlers receive `ICurrentUser` via dependency injection. Authorization decisions are made locally within the handler — no capsule calls another capsule to check permissions.

### Authorization Policy Placement

Authorization policy enforcement lives in the **pipeline**, not in individual handlers and not at the API boundary. This ensures that regardless of how the handler is invoked (HTTP, event, background job), the authorization check always runs — and that handlers contain only domain logic.

Capsule handlers declare their required roles via a `[RequiresRole]` attribute on the **command/request type**. The `AuthorizationBehavior` pipeline behavior (§18) reads these attributes and enforces them before the handler executes:

```csharp
// The command declares what roles are required
[RequiresRole("OrderManager")]
public record CreateOrderCommand(string CustomerId, IEnumerable<Item> Items) : IRequest<Guid>;

// The handler contains only domain logic — no manual auth checks
public class CreateOrderHandler : IRequestHandler<CreateOrderCommand, Guid>
{
    public async Task<Guid> Handle(CreateOrderCommand command, CancellationToken ct)
    {
        var order = Order.Create(command.CustomerId, MapItems(command.Items));
        await _repository.AddAsync(order, ct);
        await _publisher.PublishAsync(new OrderCreatedEvent(...));
        return order.Id;
    }
}
```

A handler that contains `_currentUser.IsInRole(...)` is a code-review finding — that check belongs in the pipeline behavior, not in domain logic.

### Multi-Tenancy

Tenant isolation is enforced by the shared infrastructure layer. All database queries are automatically scoped to the current tenant via a query filter or middleware — capsules do not implement tenant filtering themselves. A capsule that bypasses the tenant filter (e.g., a raw SQL query) is a boundary violation equivalent in severity to a direct cross-capsule import.

If a capsule genuinely needs to operate across tenants (e.g., a platform-admin capability), this must be declared explicitly in its `CapsuleRegistration` and reviewed as a high-risk capability.

---

## 17. Observability

Capsules do not own observability infrastructure, but they own their **observability context** — the structured fields they attach to logs, traces, and metrics.

### Structured Logging

Each capsule logs using the shared infrastructure's logging abstraction. Log entries from within a capsule must include at minimum:
- `CapsuleName` — which capsule produced the log
- `CorrelationId` — the request or event ID threading the operation together
- `UserId` / `TenantId` — from `ICurrentUser`

These fields must be populated by the capsule's own handlers, not assumed to come from middleware.

### Distributed Tracing

When a capsule publishes an event, it must propagate the current trace context in the event envelope. When a consuming capsule handles the event, it must extract and continue the trace. This ensures that a saga spanning three capsules is visible as a single trace.

The event envelope structure in `/Shared/Infrastructure/Messaging` should include a `TraceContext` field for this purpose. Capsules must not bypass it.

### Metrics

Capsules own their own domain metrics. `OrderProcessing` tracks order throughput and validation failure rates. `BillingEngine` tracks payment success rates and retry counts. These metrics are registered in `CapsuleRegistration` and emitted by capsule handlers — not by shared middleware.

The naming convention for capsule metrics: `{capsule_name}.{metric_name}` (e.g., `order_processing.orders_created_total`).

---

## 18. Pipeline Behaviors

Cross-cutting concerns — authorization checks, input validation, structured logging — must not be re-implemented manually inside every handler. If each handler wires its own auth check and validation call, the pattern diverges across capsules over time, is untestable in isolation, and adds noise that obscures business logic.

CAPSULE uses **pipeline behaviors** for this. A pipeline behavior wraps every command/query handler and runs before or after the handler body. Behaviors are registered once, globally, in the host application — capsule handlers contain only domain logic.

### Standard Behaviors

Three behaviors are provided in `/Shared/Infrastructure/Behaviors/` and registered for every handler:

**AuthorizationBehavior** — reads `[RequiresRole("...")]` attributes from the **command/request type** (`TRequest`), evaluates them against `ICurrentUser`, and throws `ForbiddenException` before the handler body executes. The attribute is placed on the command class, not on the handler class — this is because the pipeline behavior only has access to `TRequest` at runtime. Capsule handlers do not check `_currentUser.IsInRole(...)` directly.

```csharp
// The command declares required roles:
[RequiresRole("OrderManager")]
public record CreateOrderCommand(string CustomerId, IEnumerable<Item> Items) : IRequest<Guid>;

// /Shared/Infrastructure/Behaviors/AuthorizationBehavior.cs
public class AuthorizationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ICurrentUser _currentUser;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var requiredRoles = typeof(TRequest)
            .GetCustomAttributes(typeof(RequiresRoleAttribute), inherit: true)
            .Cast<RequiresRoleAttribute>()
            .Select(a => a.Role);

        foreach (var role in requiredRoles)
        {
            if (!_currentUser.IsInRole(role))
                throw new ForbiddenException($"Role '{role}' is required.");
        }

        return await next();
    }
}
```

**ValidationBehavior** — discovers all `IValidator<TRequest>` implementations for the command/query type, runs them, and throws `ValidationException` with collected errors before the handler body executes. Capsule validators remain in the capsule's `/Validation` folder; the behavior wires them in automatically.

```csharp
// /Shared/Infrastructure/Behaviors/ValidationBehavior.cs
public class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public async Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
    {
        var failures = _validators
            .Select(v => v.Validate(request))
            .SelectMany(r => r.Errors)
            .Where(f => f != null)
            .ToList();

        if (failures.Count > 0)
            throw new ValidationException(failures);

        return await next();
    }
}
```

**LoggingBehavior** — logs the start and completion (or failure) of every handler with `CapsuleName`, `RequestType`, `CorrelationId`, and duration. Capsule handlers do not call `_logger.LogInformation(...)` for entry/exit.

### Registration in the Host

All three behaviors are registered once in the host application, not in individual capsule registrations:

```csharp
// Program.cs (or host startup)
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssemblies(AppDomain.CurrentDomain.GetAssemblies());
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(AuthorizationBehavior<,>));
});
```

### What Capsule Handlers Look Like With Behaviors

A handler that previously mixed infrastructure ceremony with domain logic becomes purely domain logic:

```csharp
// BEFORE — manual ceremony in the handler
public async Task<Guid> Handle(CreateOrderCommand command, CancellationToken ct)
{
    if (!_currentUser.IsInRole("OrderManager"))
        throw new ForbiddenException();

    var validation = _validator.Validate(command);
    if (!validation.IsValid)
        throw new ValidationException(validation.Errors);

    var order = Order.Create(command.CustomerId, items);
    await _repository.AddAsync(order, ct);
    await _publisher.PublishAsync(new OrderCreatedEvent(...));
    return order.Id;
}

// AFTER — [RequiresRole] on command, validator in /Validation; handler is domain logic only
[RequiresRole("OrderManager")]
public record CreateOrderCommand(string CustomerId, IEnumerable<Item> Items) : IRequest<Guid>;

public async Task<Guid> Handle(CreateOrderCommand command, CancellationToken ct)
{
    var order = Order.Create(command.CustomerId, MapItems(command.Items));
    await _repository.AddAsync(order, ct);
    await _publisher.PublishAsync(new OrderCreatedEvent(order.Id, order.CustomerId, order.Total, order.CreatedAt));
    return order.Id;
}
```

> **The rule:** capsule handlers must not perform explicit role checks or call validators directly. These are pipeline concerns. A handler that contains `IsInRole(...)` or a manual `validator.Validate(...)` call is a code-review finding. `[RequiresRole]` is placed on the **command/request class**, not on the handler class — because `AuthorizationBehavior` resolves attributes from `TRequest` at runtime. The Bootstrap Agent scaffolds new handlers without ceremony; the Implement Agent must not add it.

---

## 19. Capsule Lifecycle

As a system matures, some capsules will be fully implemented, others will be stubs, and occasionally capsules need to be disabled in a specific environment or configuration. Without a lifecycle concept, stub capsules silently register partial services, throw runtime errors, or get removed by commenting out lines in `Program.cs`.

CAPSULE defines a lightweight lifecycle that makes each capsule's status explicit and host-visible.

### CapsuleStatus

Each capsule declares its current status as part of its `CapsuleRegistration`:

```csharp
// In /Shared/Contracts
public enum CapsuleStatus { Active, Stub, Disabled }

public record CapsuleManifest(
    string Name,
    CapsuleStatus Status,
    IReadOnlyList<string> HttpRoutes,
    IReadOnlyList<Type> PublishedEvents,
    IReadOnlyList<Type> ConsumedEvents);
```

A capsule sets its own status honestly:

```csharp
// /Features/ContactManagement/CapsuleRegistration.cs
public static class ContactManagementCapsule
{
    public static CapsuleManifest Manifest => new(
        Name: "ContactManagement",
        Status: CapsuleStatus.Stub,          // ← explicitly declared
        HttpRoutes: [],
        PublishedEvents: [],
        ConsumedEvents: []);

    public static IServiceCollection AddContactManagement(
        this IServiceCollection services,
        IConfiguration config)
    {
        if (Manifest.Status == CapsuleStatus.Disabled)
            return services;  // register nothing

        if (Manifest.Status == CapsuleStatus.Stub)
        {
            // register stub implementations only — no real infrastructure wiring
            services.AddSingleton<IContactRepository, StubContactRepository>();
            return services;
        }

        // full registration for Active capsules
        services.AddScoped<IContactRepository, ContactRepository>();
        // ...
        return services;
    }
}
```

### Host Health Endpoint

The host aggregates all registered manifests and exposes them via the `/capsules` endpoint (defined in §6):

```json
GET /capsules
[
  { "name": "OrderProcessing",    "status": "Active",   "httpRoutes": ["POST /orders", "GET /orders/{id}"], ... },
  { "name": "BillingEngine",      "status": "Active",   ... },
  { "name": "ContactManagement",  "status": "Stub",     "httpRoutes": [], ... },
  { "name": "FraudDetection",     "status": "Disabled", ... }
]
```

This gives operators a live view of which capsules are functional, which are stubs, and which are turned off — without reading `Program.cs`.

### Configuration-Driven Disable

A capsule can be disabled via configuration without touching code:

```json
// appsettings.json
{
  "Capsules": {
    "FraudDetection": { "Enabled": false }
  }
}
```

```csharp
// CapsuleRegistration reads the configuration and overrides status:
var enabled = config.GetValue<bool>("Capsules:FraudDetection:Enabled", defaultValue: true);
if (!enabled) return services;
```

> **The rule:** stub capsules must register only stub implementations — no real database connections, no outbound HTTP calls. This ensures that a `Stub` capsule cannot fail at runtime due to missing infrastructure that was never provisioned for it. The Bootstrap Agent scaffolds every new capsule as `Status: Stub` with an empty stub repository. Promoting to `Active` is a deliberate step, not the default.
