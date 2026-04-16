# Case Study: Adding NotificationManagement to capsule-demo

**Date:** 2026-04-16
**Repo:** [examples/capsule-demo](../examples/capsule-demo)
**Plan:** Lives in the Orchestra repo at `plans/case-study-add-notifications-plan.md` (sibling to the architecture repo). Kept there as a worked Tier 1b example rather than as repo-history clutter inside the demo.
**Commits:** `72d0412` (Phase 1) → `2e2d756` (Phase 2) → `fbf521d` (Phase 3) → `99d375c` (Phase 4)
**Final test count:** 41/41 passing
**Honesty disclaimer:** This is the first end-to-end test of the manifesto. It was driven by a human + Claude pair, not the (still-untested) `capsule-ai-software-factory`. Any patterns the factory will eventually generate need to match what is documented here.

---

## Why this case study exists

Before adding NotificationManagement, the demo had two capsules and one cross-capsule event (`ProjectCreatedEvent`). That proves the simplest version of the thesis but exercises almost nothing of what the manifesto actually claims. The point of this case study is to push on the under-tested parts:

| Manifesto claim | Demonstrated by |
| --- | --- |
| **§5** Capsule manifest is the public surface | All 3 capsules expose a `CapsuleManifest`; `GET /capsules` aggregates them. |
| **§6** Adding a consumer requires zero edits to the publisher | NotificationManagement consumes `ProjectCreatedEvent`; ProjectManagement was not touched in Phase 2. |
| **§7** Cross-capsule data flow is event-only | Two new events; consumers never import another capsule's namespace (enforced by NetArchTest). |
| **§7b** At-least-once delivery → idempotent handlers | Both event handlers key on a correlation string; duplicate-event tests prove it. |
| **§19** Stub → Active lifecycle | Phase 1 ships `Status: Stub`; Phase 2 promotes to `Active` with the same name and contract surface. |
| **Tier 1b** Bootstrap surface | `Program.cs` is touched once across the entire 4-phase series — only in Phase 1. |

---

## Phase summaries

### Phase 1 — Scaffold as Stub
- New event contract: `NotificationSentEvent`.
- Capsule shipped with `CapsuleStatus.Stub`. Real DI registration of `INotificationRepository` → `StubNotificationRepository` (writes throw, reads return empty).
- Manifest declares the capsule but no endpoints, no consumed events.
- Boundary tests extended for the new capsule (4 new pair tests).
- `Program.cs` modified for `AddNotificationManagement` + `MapNotificationManagement`.
- **Result:** 25/25 tests pass. `GET /capsules` returns 3 manifests.

### Phase 2 — Promote to Active, consume `ProjectCreatedEvent`
- `Stub → Active` lifecycle transition: same capsule name, same manifest record type — only the `Status`, `HttpRoutes`, `ConsumedEvents` change, plus the wiring is swapped from stub to in-memory.
- `HandleProjectCreatedHandler` registered as `IEventHandler<ProjectCreatedEvent>`.
- This made `ProjectCreatedEvent` a **two-consumer event** (TaskManagement was already consuming it). Adding the second consumer required **zero edits** to ProjectManagement — the multi-consumer pattern proven for the first time in this demo.
- **Result:** 31/31 tests pass.

### Phase 3 — TaskManagement publishes `TaskCreatedEvent`
- New event contract: `TaskCreatedEvent`.
- `CreateTaskHandler` injected with `IEventPublisher`, publishes after persistence.
- TaskManagement manifest declares `PublishedEvents: [TaskCreatedEvent]`.
- **Scope discipline:** NotificationManagement was deliberately not touched in this commit. Adding a published event is a TaskManagement-internal change; whether/when other capsules subscribe is their decision.
- **Result:** 38/38 tests pass.

### Phase 4 — NotificationManagement consumes `TaskCreatedEvent`
- `HandleTaskCreatedHandler` registered as `IEventHandler<TaskCreatedEvent>`.
- Manifest `ConsumedEvents` grows to `[ProjectCreatedEvent, TaskCreatedEvent]`.
- **End-to-end:** `POST /projects` → `POST /tasks` produces 2 notifications (verified live).
- **Result:** 41/41 tests pass.

---

## What the manifesto got right

1. **The manifest is the most useful single artifact.** Once `GET /capsules` exists, every architectural question ("who publishes this?", "who consumes that?") has a one-line answer. Skimming `/capsules` was faster than reading code at every checkpoint.

2. **Capsule-local read models work.** TaskManagement's `ProjectSummaryForTasks` and NotificationManagement's `Notification` are both purely local. Neither capsule needed any inter-process query, just the events. Replaying events would rebuild both stores. No cross-capsule joins crept in.

3. **Idempotent handlers were trivial to add.** A `correlationKey` field on the entity plus an `ExistsForCorrelationKeyAsync` method on the repository. Two lines of guard code in each handler. Tested by delivering the same event twice and asserting count==1. The fact that this discipline is enforced at the repository layer means future event sources (an outbox, a queue) don't change the handler shape at all.

4. **NetArchTest catches what discipline forgets.** When laying down the new boundary tests, I deliberately tried to add a `using CapsuleDemo.Api.Features.ProjectManagement` line to a NotificationManagement file to confirm the test fails — it did, with a useful message. This test is cheap, fast, and removes an entire class of "we'll be careful" failures.

5. **Stub → Active is a real transition, not bookkeeping.** Phase 1's stub was useful: it kept the host bootable, made the capsule appear in `/capsules` with `Status: "Stub"` so any tooling could see "this exists but isn't wired", and forced the contract conversations to happen before the implementation conversations. Promoting to Active in Phase 2 was a single-PR-sized change and didn't touch any other capsule.

---

## What the manifesto got wrong (or didn't say)

1. **The plan said `Notification` belongs in Phase 2. Phase 1's repository contract needed it.**
   The plan placed `Domain/Notification.cs` in Phase 2 alongside the in-memory repository. But Phase 1's `INotificationRepository` had to reference `Notification` to be a real interface, not just a marker. Solution: I created `Domain/Notification.cs` in Phase 1 mirroring the existing `ProjectSummaryForTasks` factory pattern. **Lesson:** plans about layered scopes should think in terms of "what minimum types make the next layer compile" rather than "what file goes in what phase."

2. **`InProcessEventPublisher` swallows handler exceptions.** This is documented (§7b — handler failures are logged, not propagated) but the consequences only became real once the second consumer existed. With one consumer, "swallowed" is fine because the consumer is mostly unobservable. With two, you get *partial* delivery: TaskManagement's read model updates, NotificationManagement's notification fails, the publisher's transaction commits anyway. This is honest behavior for an in-process demo, but the manifesto should say more loudly: **the moment you need at-least-once with retries, you replace this publisher with an outbox.** A "production checklist" item should be added.

3. **There is no test of the multi-consumer dispatch.** The unit tests verify each handler in isolation. The end-to-end smoke test confirmed both consumers fire. But there is no automated test that asserts "publishing `ProjectCreatedEvent` causes both `HandleProjectCreatedHandler`s to be invoked." This should be a `WebApplicationFactory`-based integration test. Adding it is a follow-up.

4. **`AssigneeId` on `TaskCreatedEvent` is a hidden coupling.** The handler in NotificationManagement says "the assignee is the recipient." That is a *policy* decision. If another consumer wanted to notify the project owner instead, they'd need a different field. The manifesto's "events carry the data, not pointers" rule shifts this kind of policy into the consumer where it belongs — but it also means events tend to grow wide. We need a guideline: **an event should carry the union of fields any future consumer might need, accepted as additive cost on the publisher.** The current `TaskCreatedEvent` is already at 5 fields after one consumer.

5. **No automation flagged the manifest desynchronization risk.** When Phase 3 added `PublishedEvents: [TaskCreatedEvent]`, nothing in the test suite would have caught it if I'd forgotten. The manifest can drift from the actual `IEventPublisher` calls. **Follow-up:** an architecture test that walks the assembly, finds every `eventPublisher.PublishAsync<T>(...)` call site, and asserts the event type appears in the owning capsule's manifest. Same for handlers vs. `ConsumedEvents`.

---

## Surprises

- **The plan held up almost exactly as written, with one exception (§above) — `Notification` slid back from Phase 2 to Phase 1.** I'd flag this as the more honest case: the plan was useful but not perfect, and the deviation was caught at implementation time, not in review. A more rigorous Conductor pass might have caught it earlier.

- **The `Stub → Active` flip in Phase 2 was the smallest commit.** I expected it to be the riskiest because it changes runtime behavior. In practice, because the manifest was the only thing other code looked at, "promoting" was just deleting the stub repository and changing one enum value. **The manifest discipline pays back exactly here.**

- **Writing the contract test before the type compiles (TDD red) is psychologically harder than expected.** I had to consciously suppress the urge to write the production type first. The `error CS0246: The type or namespace name 'TaskCreatedEvent' could not be found` output is what makes "red" tangible. Worth keeping.

- **41 tests run in 46ms.** The whole suite is fast enough that there's no excuse not to run it on every save.

---

## What this means for the rest of CAPSULE

### For the manifesto
- Add a §X "Production checklist" calling out the in-process publisher's at-least-once gap and the recommended outbox swap.
- Add a §X+1 "Manifest discipline" section recommending the publisher/consumer assertion test.
- Add a §X+2 "Event field policy" guideline: events should carry the union of fields current and reasonably-foreseen consumers need; additive growth is the cost of the pattern.
- Strengthen §19 with a concrete sub-pattern: a Stub capsule's repository must throw on writes and return empty/null on reads.

### For Orchestra
- The plan template should ask explicitly: "Does each phase compile in isolation? List the minimum types each phase introduces."
- Plans should require a "negative scope" line per phase ("Phase 3 does NOT touch NotificationManagement"). Phase 3 of this plan had this line and it kept the diff focused.

### For the software factory
- The factory should generate, not just the production code, but the contract test, the boundary test, and the manifest update for any new event. The discipline isn't optional — it's what keeps the patterns honest.
- The factory should refuse to generate a capsule without a manifest. The manifest is the contract, not the wiring.

### For capsule-demo
- The demo is now genuinely interesting to read. The README should walk a new visitor through the 4 phases as the on-ramp, not just point them at the code.

---

## Numbers, for the record

| Metric | Before Phase 1 | After Phase 4 |
| --- | --- | --- |
| Capsules | 2 | 3 |
| Cross-capsule events | 1 | 3 |
| Capsules with consumers | 1 | 2 |
| Single event with multiple consumers | 0 | 1 (`ProjectCreatedEvent`) |
| Total tests | 16 | 41 |
| Boundary tests | 2 | 6 |
| Contract tests | 5 | 15 |
| Files in `/Shared/Contracts` | 6 | 8 |
| Files outside `Features/NotificationManagement/` modified across the 4 phases | 5 (Program.cs, TaskHandlers.cs, TaskManagementCapsule.cs, ContractTests.cs, BoundaryTests.cs) |

---

## Conclusion

The 4-phase exercise is the strongest evidence so far that the manifesto's patterns hold up under change rather than just on greenfield day-one. The biggest open question — and the one the next case study should target — is **how the patterns survive contact with real I/O** (a database, a message broker, an outbox). Everything in this demo is in-memory; the publisher's swallow-on-failure behavior is academic until persistence is real.

The biggest *surprise* was how cheap the architecture work felt once the manifest discipline was in place. The Stub → Active flip was a 30-line commit. Adding a third capsule did not feel architecturally heavier than adding a sixth method to an existing service.
