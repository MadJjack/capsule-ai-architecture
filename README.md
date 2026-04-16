# CAPSULE Architecture

**Composable AI-Driven Platform Using Layered Encapsulation**

> *Local change must have local impact.*

CAPSULE is a software architecture pattern designed for modern SaaS platforms where AI agents are active participants in development. It gives AI coding tools a bounded, safe context to work in — so they ship features fast without introducing hidden coupling across your codebase.

---

## Why this exists

Over the past couple of years, the way we write software has changed. Working with AI day-to-day, our velocity has gone up dramatically — and so has the cost of two things that used to be manageable:

- **Things breaking in unrelated parts of the codebase.** A change in one corner now reaches further than it used to, because the agent touched files across boundaries to make the local task easier.
- **Architectural consistency.** Each session forgets the previous one's conventions. The codebase slowly stops looking like one author wrote it.

CAPSULE is what came out of rethinking how to write software when AI is a daily participant. The goal is not to slow the AI down — it is to give it a bounded folder where it can move fast without making the next session's job harder.

---

## The Core Problem

When you let an AI agent work on your codebase with no boundaries, it will:

- Introduce cross-module dependencies that look reasonable locally but compound into fragility
- Touch files across multiple concerns to satisfy a single task
- Create coupling that no individual developer would have written, but that no one catches in review

CAPSULE solves this by making the boundary **structural, not aspirational**.

---

## What CAPSULE Is

A set of conventions that organize a SaaS application into **Feature Capsules** — self-contained units that each own a single business capability end-to-end.

```
/Features
  /OrderProcessing      ← owns everything about processing an order
  /BillingEngine        ← owns everything about billing
  /NotificationService  ← owns everything about notifications
  /UserOnboarding       ← owns everything about onboarding

/Shared
  /Contracts            ← events and interfaces capsules use to talk to each other
  /Infrastructure       ← thin shared infrastructure (messaging, storage, auth)
  /Kernel               ← shared utilities (Result, Guard, PagedList)
```

Capsules **never reference each other directly**. They communicate exclusively through events and contract interfaces defined in `/Shared/Contracts`.

---

## Why It Works for AI Development

| Without CAPSULE | With CAPSULE |
|---|---|
| AI sees the whole codebase | AI sees one capsule folder |
| AI can couple anything to anything | Boundary violations are caught at lint/compile time |
| Cross-module changes require careful review | Cross-module changes are structurally impossible without a contract |
| Regression risk grows with every AI session | Blast radius is contained to the declared capsule |

**The AI Regression Rule:**
> An AI-generated change that touches files in more than one capsule folder requires human review before merge.

One rule. Dramatically reduced coupling.

---

## Three Tiers of AI Agency

Not all AI tasks carry the same risk. CAPSULE defines three tiers:

| Tier | Role | Blast Radius |
|---|---|---|
| **Tier 1 — Capsule-Scoped Agent** | Feature work, bug fixes, refactoring | Single capsule folder |
| **Tier 1b — Bootstrap Agent** | New capsule from scratch | New capsule + host registration |
| **Tier 2 — Contract Agent** | Propose new events/interfaces | `/Shared/Contracts` only, proposals only |
| **Tier 3 — Architect Agent** | Analysis, dependency graphs, split proposals | Read-only, no code |

The tier is declared in the AI session prompt before any code is written. See [`/prompts`](./prompts/) for copy-paste ready templates.

---

## Stack Agnostic

CAPSULE works in any language or framework. The examples in this repo use C# / .NET conventions, but the boundaries, folder structure, and contract patterns apply equally in:

- TypeScript / Node.js
- Python
- Go
- Java / Kotlin
- Any other runtime

Substitute `import` for `using`, `npm` for `NuGet`, `@deprecated` for `[Obsolete]`. The architecture is identical.

---

## What CAPSULE Is Not

- **Not microservices** — all capsules live in one deployable unit initially
- **Not DDD** — borrows bounded context language but skips tactical DDD ceremony
- **Not a framework** — conventions enforced by discipline, folder structure, and optional static analysis

---

## Contents

| Path | Description |
|---|---|
| [`docs/manifesto.md`](./docs/manifesto.md) | Full CAPSULE Architecture Manifesto |
| [`docs/agent-tiers.md`](./docs/agent-tiers.md) | AI agent tier definitions, sequencing guide, and escalation flowchart |
| [`docs/comparisons.md`](./docs/comparisons.md) | How CAPSULE compares to Clean Architecture and Vertical Slice |
| [`docs/example.md`](./docs/example.md) | Concrete worked example: OrderProcessing capsule end-to-end (C#) |
| [`examples/capsule-demo/`](./examples/capsule-demo/) | Runnable C#/.NET demo: three capsules, three shared events (one with two consumers), NetArchTest-enforced boundaries, 41 tests |
| [`docs/case-study-notifications.md`](./docs/case-study-notifications.md) | Honest writeup of adding a third capsule across 4 phases — what the manifesto got right, what it got wrong, what's still missing |
| [`docs/stacks/typescript.md`](./docs/stacks/typescript.md) | TypeScript / Node.js translation of the CAPSULE pattern |
| [`prompts/tier1-capsule-agent.md`](./prompts/tier1-capsule-agent.md) | Copy-paste prompt: Capsule-Scoped Agent |
| [`prompts/tier1b-bootstrap-agent.md`](./prompts/tier1b-bootstrap-agent.md) | Copy-paste prompt: New Capsule Bootstrap Agent |
| [`prompts/tier2-contract-agent.md`](./prompts/tier2-contract-agent.md) | Copy-paste prompt: Contract Agent |
| [`prompts/tier3-architect-agent.md`](./prompts/tier3-architect-agent.md) | Copy-paste prompt: Architect Agent |

---

## Getting Started

1. Read the [Manifesto](./docs/manifesto.md) — start with sections 1–3 and 8
2. Use the [Pre-Session Checklist](./docs/agent-tiers.md#pre-session-checklist) before every AI coding session
3. Copy the right [prompt template](./prompts/) into your AI tool of choice
4. Enforce boundaries with architecture tests ([NetArchTest](https://github.com/BenMorris/NetArchTest) for .NET, [dependency-cruiser](https://github.com/sverweij/dependency-cruiser) for JS/TS)

---

## Contributing

See [CONTRIBUTING.md](./CONTRIBUTING.md).

---

## License

MIT
