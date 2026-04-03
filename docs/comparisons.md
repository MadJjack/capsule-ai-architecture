# CAPSULE vs Other Architectures

This document addresses the most common questions when evaluating CAPSULE against existing patterns.

---

## vs Clean Architecture

Clean Architecture organizes code by **technical layer** — Domain, Application, Infrastructure, Presentation — with a strict dependency rule where outer layers depend on inner layers. It is excellent for keeping business logic pure and infrastructure concerns separate.

CAPSULE's primary axis is different: it organizes code by **business capability**. Within each capsule, Clean Architecture's layering is still present (`/Domain`, `/Application`, `/Data`, `/Api`). CAPSULE adds a higher-level constraint: *those layers must never escape the capsule boundary.*

The key distinction in practice:

|  | Clean Architecture | CAPSULE |
|---|---|---|
| Primary axis | Technical layer | Business capability |
| Cross-domain coupling | Allowed via interfaces | Prevented by boundary rule |
| AI coding unit | Full codebase | Single capsule folder |
| Failure isolation | Incidental | Explicit design goal |
| AI blast radius | Whole system | Single capsule |

**CAPSULE is complementary to Clean Architecture, not a replacement.** Think of Clean Architecture as the *internal structure* of each capsule, and CAPSULE as the *inter-capsule* boundary system. You can and should apply Clean Architecture's dependency rule *within* each capsule.

---

## vs Vertical Slice Architecture

Vertical Slice Architecture (VSA) organizes code around individual **use cases or features** — one folder per operation (`CreateOrder`, `GetOrder`, `CancelOrder`). It eliminates horizontal layers entirely. Each slice owns its full stack from endpoint to database.

CAPSULE agrees with VSA's instinct to eliminate unnecessary abstraction, but draws the boundary at **business capability** rather than individual operation. `CreateOrderHandler` and `GetOrderHandler` both live inside `OrderProcessing` — they are not separate slices.

Why? Because operations within the same business capability share domain objects, validation rules, and data access patterns. Splitting them into separate slices creates duplication without isolation benefit. Splitting `OrderProcessing` from `BillingEngine` provides real isolation because they have genuinely independent reasons to change.

|  | Vertical Slice | CAPSULE |
|---|---|---|
| Boundary unit | Individual operation | Business capability |
| Shared domain objects | Duplicated per slice | Shared within capsule |
| Cross-boundary communication | Not specified | Event-driven contracts |
| AI session scope | Single operation | Full capability |

If your application has very simple, independent operations with no shared domain logic, VSA may be simpler. If you have a SaaS platform where capabilities interact and teams (or AI agents) work on different domains concurrently, CAPSULE's capability-level boundary provides better isolation without the duplication cost of per-operation slicing.

---

## vs Microservices

CAPSULE is **not microservices**. All capsules live in the same deployable unit initially.

| | Microservices | CAPSULE |
|---|---|---|
| Deployment unit | Independent per service | Single monolith initially |
| Network boundary | Hard (HTTP/gRPC) | Soft (in-process events) |
| Operational complexity | High | Low |
| Extraction path | Already extracted | Optional, when justified |
| AI development | Complex distributed context | Simple bounded folder |

CAPSULE does make future microservice extraction *possible* — the event-driven boundaries and contract interfaces map cleanly to service APIs. But extraction is not the goal. The goal is cognitive isolation and safe AI development, achievable without the operational overhead of distributed systems.

---

## Summary

| Pattern | Use when... |
|---|---|
| **Clean Architecture** | You want to enforce dependency direction within a module |
| **Vertical Slice** | You have very simple, fully independent operations with no shared domain |
| **Microservices** | You need independent deployment, scaling, or polyglot teams |
| **CAPSULE** | You're building a multi-capability SaaS and want fast, AI-safe development with explicit boundaries |

CAPSULE layers *on top of* Clean Architecture and is a more opinionated alternative to VSA for complex domains. It is a complement to microservices, not a replacement.
