# Task Plan: Add NotificationManagement Capsule

**Status:** DONE — see [docs/case-study-notifications.md](../../../docs/case-study-notifications.md) for findings.
**Date:** 2026-04-16
**Capsule:** NotificationManagement (new)
**Tier:** 1b — Bootstrap (new capsule + one host registration)
**Conductor:** capsule-ai-orchestra
**Related capsules touched:** TaskManagement (Phase 3 only — capsule-scoped Tier 1)

---

## Summary

Add a `NotificationManagement` capsule that sends notifications in response to events from other capsules. This is a **dogfooding case study**: it deliberately exercises the parts of the manifesto the existing demo does not yet demonstrate.

What the new capsule does:

- Subscribes to `ProjectCreatedEvent` (already published by `ProjectManagement`).
- Subscribes to `TaskCreatedEvent` (newly published by `TaskManagement` in Phase 3).
- Persists a `Notification` per event (in-memory; would be email/SMS in production).
- Publishes `NotificationSentEvent` after each successful send.
- Exposes `GET /notifications` and `GET /notifications/{id}`.
- Bootstraps as `CapsuleStatus.Stub` in Phase 1, promoted to `Active` in Phase 2.

---

## Why this case study

The existing two-capsule demo proves the simplest version of the thesis (one publisher, one consumer, one event). This plan exercises five things the demo does not currently cover:

1. **Multiple consumers of a single event** — both `TaskManagement` and `NotificationManagement` will consume `ProjectCreatedEvent`. Validates that adding a consumer requires zero changes to the publisher.
2. **A second cross-capsule event** — `TaskCreatedEvent`. Validates the event-publishing path for a capsule that previously only consumed.
3. **A third published event** — `NotificationSentEvent`. Demonstrates that even a "leaf" capsule can publish for downstream consumers later.
4. **The `Stub → Active` lifecycle transition** documented in §19 of the manifesto. Phase 1 ships a Stub; Phase 2 promotes it.
5. **The Tier 1b bootstrap surface** — `Program.cs` registration. The only file outside the new capsule's folder that gets touched.

Findings from each phase will be written up in `docs/case-study-notifications.md` in the architecture repo.

---

## Phase Breakdown

### Phase 1 — Bootstrap NotificationManagement as Stub + add NotificationSentEvent contract

**Tier:** 1b — touches one file outside the new capsule (`Program.cs`)
**Scope:**
- New: `src/CapsuleDemo.Api/Features/NotificationManagement/` (entire folder)
- New: `src/CapsuleDemo.Shared/Contracts/Events/NotificationSentEvent.cs`
- Modified: `src/CapsuleDemo.Api/Program.cs` (one `AddNotificationManagement` call + one `MapNotificationManagement` call)

**Files to create:**
- `Features/NotificationManagement/NotificationManagementCapsule.cs` — manifest with `Status: CapsuleStatus.Stub`, `PublishedEvents: [typeof(NotificationSentEvent)]`, `ConsumedEvents: []`. The `AddNotificationManagement` method registers only the manifest + a stub repository implementation. No real wiring.
- `Features/NotificationManagement/Contracts/INotificationRepository.cs` — capsule-internal contract.
- `Features/NotificationManagement/Data/StubNotificationRepository.cs` — throws `NotImplementedException` from any write method, returns empty from any read. Per the manifesto rule: "stub capsules must register only stub implementations — no real database connections."
- `Shared/Contracts/Events/NotificationSentEvent.cs` — record `(Guid NotificationId, string Recipient, string Channel, DateTimeOffset OccurredAt)` with the breaking-change comment.

**Tests:**
- `tests/CapsuleDemo.Tests/Architecture/ContractTests.cs` — extend with `NotificationSentEvent_IsRecord`, `NotificationSentEvent_LivesInSharedContracts_NotInAFeatureCapsule`, `NotificationSentEvent_HasRequiredProperties`. Mirrors the existing `ProjectCreatedEvent` tests.
- `tests/CapsuleDemo.Tests/Architecture/BoundaryTests.cs` — extend with `NotificationManagement_HasNoDependencyOn_ProjectManagement` and `NotificationManagement_HasNoDependencyOn_TaskManagement` (both directions for each pair). 6 tests total (existing 2 + 4 new).
- No functional tests for the stub yet — there's no behavior to test.

**TDD cycle:**
1. Write `NotificationSentEvent` contract tests (will fail — type doesn't exist).
2. Add the event record. Tests pass.
3. Write extended boundary tests (will pass trivially since no notification code exists).
4. Scaffold the capsule folder + manifest + stub repository.
5. Wire into `Program.cs`. Run app, verify `GET /capsules` returns 3 manifests with NotificationManagement marked `"Status": "Stub"`.

**Enterprise agents required:**
- **Contract Validator** — must approve `NotificationSentEvent` before commit. New event in `/Shared/Contracts`.

**Human checkpoint:** Confirm `NotificationSentEvent` payload shape is right before it becomes the durable contract. Once consumers exist, renaming or removing fields is a breaking change.

**Definition of done:**
- `dotnet test` green.
- `dotnet run --project src/CapsuleDemo.Api` boots cleanly.
- `curl localhost:<port>/capsules` returns 3 manifests, NotificationManagement shows `"Status": "Stub"`.
- No code in the new capsule does any real work yet.

---

### Phase 2 — Promote NotificationManagement to Active + consume ProjectCreatedEvent

**Tier:** 1 — capsule-scoped, single-folder change
**Scope:** `src/CapsuleDemo.Api/Features/NotificationManagement/` only

**Files to create:**
- `Features/NotificationManagement/Domain/Notification.cs` — domain aggregate with `Id`, `Channel`, `Recipient`, `Subject`, `Body`, `SentAt`. Factory method `Create(...)`.
- `Features/NotificationManagement/Application/NotificationCommands.cs` — `GetNotificationByIdQuery`, `ListNotificationsQuery`, `NotificationDto` records. **No `[RequiresRole]` on queries** — read access is open in this demo. (A `[RequiresRole]` could be added in a follow-up.)
- `Features/NotificationManagement/Application/NotificationHandlers.cs` — query handlers only. No write-side MediatR command; writes happen via the event handlers.
- `Features/NotificationManagement/Application/HandleProjectCreatedHandler.cs` — `IEventHandler<ProjectCreatedEvent>`. Idempotent (checks if a notification already exists for `(ProjectCreatedEvent, ProjectId)` correlation key). Writes a notification with `Channel = "log"`, then publishes `NotificationSentEvent`.
- `Features/NotificationManagement/Application/INotificationSender.cs` + `LogNotificationSender.cs` — internal abstraction so the event handler doesn't directly depend on `ILogger`. Production would swap in `EmailNotificationSender`, `SmsNotificationSender`, etc.
- `Features/NotificationManagement/Data/InMemoryNotificationRepository.cs` — replaces the stub.
- `Features/NotificationManagement/Api/NotificationEndpoints.cs` — `GET /notifications` and `GET /notifications/{id}`.

**Files to modify:**
- `Features/NotificationManagement/NotificationManagementCapsule.cs` — flip `Status: CapsuleStatus.Stub` → `CapsuleStatus.Active`. Update `ConsumedEvents: [typeof(ProjectCreatedEvent)]`. Update `HttpRoutes`. Register the real repository, the event handler, the sender, the validators.
- `Features/NotificationManagement/Data/StubNotificationRepository.cs` — delete (no longer needed). The `Stub → Active` transition replaces it with the real implementation.

**Tests:**
- `tests/CapsuleDemo.Tests/NotificationManagement/HandleProjectCreatedHandlerTests.cs` — two tests mirroring `TaskManagement/HandleProjectCreatedHandlerTests.cs`: `NewProject_CreatesNotification`, `DuplicateEvent_IsIdempotent`.
- `tests/CapsuleDemo.Tests/NotificationManagement/NotificationQueryHandlerTests.cs` — happy path for `GetNotificationByIdQuery` and `ListNotificationsQuery`.

**Enterprise agents required:**
- **Code Review** — confirm event handler is idempotent, confirm no `IsInRole` / direct validator calls in handlers, confirm `NotificationManagement` has no imports from `ProjectManagement` or `TaskManagement` namespaces.

**Human checkpoint:** Confirm the `Stub → Active` transition is visible at `GET /capsules` after the change.

**Definition of done:**
- `dotnet test` green (existing 9 tests + 4 new).
- After `POST /projects`, a notification appears in `GET /notifications`.
- `GET /capsules` shows NotificationManagement `"Status": "Active"`, `"ConsumedEvents": ["ProjectCreatedEvent"]`, `"PublishedEvents": ["NotificationSentEvent"]`.
- Both `TaskManagement` and `NotificationManagement` independently react to a single `ProjectCreatedEvent` — multi-consumer pattern proven.

---

### Phase 3 — TaskManagement begins publishing TaskCreatedEvent

**Tier:** 1 — capsule-scoped to TaskManagement
**Scope:** `src/CapsuleDemo.Api/Features/TaskManagement/` + `src/CapsuleDemo.Shared/Contracts/Events/`

**Why this phase exists separately:** A capsule that gains a published event changes its public surface. Per §6, the manifest must be updated. Per §12, the new event must go through Contract Validator review even though it's additive. This phase keeps the change inside `TaskManagement` and `Shared/Contracts` and explicitly does NOT touch `NotificationManagement`.

**Files to create:**
- `Shared/Contracts/Events/TaskCreatedEvent.cs` — `(Guid TaskId, Guid ProjectId, string Title, string AssigneeId, DateTimeOffset OccurredAt)`.

**Files to modify:**
- `Features/TaskManagement/Application/TaskHandlers.cs` — `CreateTaskHandler` injects `IEventPublisher`, publishes `TaskCreatedEvent` after `repository.AddAsync`.
- `Features/TaskManagement/TaskManagementCapsule.cs` — manifest gets `PublishedEvents: [typeof(TaskCreatedEvent)]`.

**Tests:**
- `tests/CapsuleDemo.Tests/Architecture/ContractTests.cs` — extend with TaskCreatedEvent shape tests.
- `tests/CapsuleDemo.Tests/TaskManagement/CreateTaskHandlerTests.cs` — extend to verify `TaskCreatedEvent` is published when a task is created (using NSubstitute on `IEventPublisher`).

**Enterprise agents required:**
- **Contract Validator** — approve the new event before commit.
- **Code Review** — confirm no other capsule's namespace was touched.

**Human checkpoint:** Confirm `TaskCreatedEvent` payload is correct before it becomes durable.

**Definition of done:**
- `dotnet test` green.
- `GET /capsules` shows TaskManagement publishing `TaskCreatedEvent`.

---

### Phase 4 — NotificationManagement consumes TaskCreatedEvent

**Tier:** 1 — capsule-scoped to NotificationManagement
**Scope:** `src/CapsuleDemo.Api/Features/NotificationManagement/` only

**Files to create:**
- `Features/NotificationManagement/Application/HandleTaskCreatedHandler.cs` — `IEventHandler<TaskCreatedEvent>`. Idempotent. Sends a notification, publishes `NotificationSentEvent`.

**Files to modify:**
- `Features/NotificationManagement/NotificationManagementCapsule.cs` — register the new handler. Manifest `ConsumedEvents` becomes `[typeof(ProjectCreatedEvent), typeof(TaskCreatedEvent)]`.

**Tests:**
- `tests/CapsuleDemo.Tests/NotificationManagement/HandleTaskCreatedHandlerTests.cs` — happy path + idempotency.

**Enterprise agents required:**
- **Code Review** — same checks as Phase 2.

**Human checkpoint:** End-to-end: `POST /projects` then `POST /tasks` produces 2 notifications (one for each event).

**Definition of done:**
- `dotnet test` green.
- `GET /capsules` shows NotificationManagement consuming both events.
- All four phases combined exercise: 2 publishers, 2 events shared across boundaries, 1 capsule with two consumers, 3 capsules total — every pattern from §5–§7b of the manifesto demonstrated.

---

## Constraints

- **No capsule may import any other capsule's namespace.** Enforced by the extended `BoundaryTests` after Phase 1.
- **Event handlers must be idempotent** — at-least-once delivery assumed even though the in-process publisher is currently fire-and-forget. This keeps the demo upgradeable to an outbox-backed publisher without rewriting handlers.
- **Stub capsules ship no real wiring.** The Phase 1 stub repository must throw on writes.
- **No `[RequiresRole]` on event handlers.** Authorization is for command/query types, not for event-driven side effects.
- **Cross-capsule data flow is event-only.** `NotificationManagement` must not query `ProjectManagement` or `TaskManagement` data directly. If it needs a field, the producing capsule adds it to the event payload (additive change).
- **`Program.cs` is touched once per phase that adds host wiring** — only Phase 1 touches it (the bootstrap call). Phases 2–4 do not modify `Program.cs`.

---

## Out of Scope

- No real notification delivery. `LogNotificationSender` writes to `ILogger`. Email/SMS adapters would be a separate plan.
- No persistence beyond in-memory. The whole demo is in-memory; this capsule follows suit.
- No retry / dead-letter for failed notifications. The current `InProcessEventPublisher` swallows handler exceptions; reliability is a known production gap documented in §7b of the manifesto.
- No notification preferences / opt-out. A `NotificationPreferences` capsule would be a separate plan.
- No `NotificationSentEvent` consumers in this plan. We publish it for completeness; downstream consumers (e.g., audit logging) are future work.

---

## Approval

This is a **DRAFT plan**. The Conductor pattern requires human sign-off before any phase begins.

To approve: change `Status:` at the top of this file to `APPROVED` and confirm the four phases are correctly scoped.

To revise: add a `## Revisions Requested` section below and the Conductor will produce a new draft.

To abort: change `Status:` to `ABORTED` and the work stops.
