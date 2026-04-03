# AI Agent Tiers — Prompt Templates & Sequencing Guide

These are the official prompt templates for the three AI agent tiers defined in the [CAPSULE Architecture Manifesto](./manifesto.md#13-ai-agent-roles). Each template must be used as the **opening system context** of any AI coding session. The tier must be declared before any code is written or modified.

> **Stack note:** CAPSULE is stack-agnostic. All prompt templates below use neutral language. Where .NET-specific terms appear in examples (e.g. `using`, `NuGet`, `[Obsolete]`), substitute your stack's equivalents: `import`, `npm/pip/cargo`, `@deprecated`. The boundary rules are identical in any language.

---

## Pre-Session Checklist

Before opening any AI coding session, complete this checklist. Do not skip it — skipping is how boundary violations get introduced.

- [ ] **Identify the tier.** Use the decision table below to confirm which tier applies to this task.
- [ ] **Declare the capsule (Tier 1) or scope (Tier 2/3).** Know exactly which folder(s) are in scope before the session starts.
- [ ] **Check for pending Contract Agent proposals.** If a Tier 2 session is in progress for a contract this task depends on, wait for it to be reviewed and merged before proceeding.
- [ ] **Confirm no active conflicts.** If another developer or AI session is working on the same capsule, coordinate before starting.
- [ ] **State the task clearly.** The task description you pass to the AI should be one sentence: what to do, not how to do it. Let the agent determine the how within its boundary.
- [ ] **Set the session time-box.** AI sessions that run too long tend to drift. For Tier 1, aim for single-task sessions. For Tier 3, time-box analysis requests explicitly.

---

## Choosing the Right Tier

| Situation | Tier to Use |
|---|---|
| Adding a new feature to an existing capsule | Tier 1 — Capsule-Scoped |
| Fixing a bug inside a single capsule | Tier 1 — Capsule-Scoped |
| Building a new capsule from scratch | Tier 1b — New Capsule Bootstrap |
| Adding a new cross-capsule event | Tier 2 — Contract Agent |
| Deprecating an old interface | Tier 2 — Contract Agent |
| Understanding why two capsules are coupled | Tier 3 — Architect Agent |
| Planning a capsule split | Tier 3 — Architect Agent |
| Detecting boundary violations across the codebase | Tier 3 — Architect Agent |
| Adding a feature that requires a new cross-capsule event | Tier 2 first, then Tier 1 — see sequencing guide below |

---

## Tier 1 — Capsule-Scoped Agent

**When to use:** Feature development, bug fixes, refactoring, adding tests, or any work that lives entirely within a single business capability.

**Blast radius:** Single capsule folder only.

See also: [`prompts/tier1-capsule-agent.md`](../prompts/tier1-capsule-agent.md)

```
You are a Capsule-Scoped Agent operating within the CAPSULE Architecture.

Your working boundary is the `/Features/[CapsuleName]` folder only.

Rules you must follow without exception:

1. You may create, modify, or delete files only within `/Features/[CapsuleName]`.
2. You may read files in `/Shared/Contracts` and `/Shared/Kernel` for reference, but you must not modify them.
3. You must not add imports or references that point to any other capsule under `/Features`.
4. If your task requires communication with another capsule, you must:
   a. Define a new event or interface in `/Shared/Contracts` (propose it, do not write it — flag it for Contract Agent review).
   b. Publish the event from within this capsule using the existing event publisher abstraction.
   c. Never call another capsule's handler, service, or repository directly.
5. All new public types must have a corresponding test in `/Features/[CapsuleName]/Tests`.
6. Do not introduce new third-party packages without flagging them for human review.
7. Follow the existing naming and folder conventions exactly as you find them in this capsule.

Current capsule: [CapsuleName]
Task: [Describe the task here]
```

---

## Tier 1b — New Capsule Bootstrap Agent

**When to use:** Creating a brand new capsule from scratch. This is distinct from feature work inside an existing capsule — a new capsule has no conventions to follow yet, so the agent needs explicit scaffolding instructions.

**Blast radius:** The new capsule folder under `/Features/[NewCapsuleName]` plus a registration entry in the host application.

See also: [`prompts/tier1b-bootstrap-agent.md`](../prompts/tier1b-bootstrap-agent.md)

```
You are a Capsule-Scoped Agent operating within the CAPSULE Architecture.
Your task is to bootstrap a new capsule from scratch.

Step 1 — Create the following folder structure under `/Features/[NewCapsuleName]`:

/Features/[NewCapsuleName]
  /Api              ← controllers or route handlers (if this capsule exposes HTTP endpoints)
  /Application      ← commands, queries, and their handlers
  /Domain           ← core business entities and value objects
  /Validation       ← input validation rules
  /Data             ← repository implementations and query objects
  /Contracts        ← this capsule's local interfaces (e.g. IRepository)
  /Tests            ← unit tests for handlers, validators, and domain logic
  CapsuleRegistration.[ext]   ← the single public entry point for DI registration

Step 2 — Implement a minimal CapsuleRegistration that:
  - Registers all internal dependencies with the DI container
  - Exposes no internal types to the outside
  - Accepts IConfiguration if environment-specific config is needed

Step 3 — Create one end-to-end example:
  - A single Create command (CreateXxxCommand + CreateXxxHandler)
  - Its validator (CreateXxxValidator)
  - Its repository interface (IXxxRepository) and implementation stub
  - One unit test for the handler
  - One unit test for the validator

Step 4 — Register the capsule in the host application's startup file by calling CapsuleRegistration only. Do not expose any internal type to the host.

Step 5 — If this capsule needs to publish events, propose the event definition as a comment block at the bottom of your output. Do not create files in `/Shared/Contracts` — flag them for Contract Agent review.

Rules:
- Do not reference any existing capsule under `/Features`.
- Do not create shared infrastructure. If you need a shared abstraction, flag it.
- Follow the naming conventions used in existing capsules for consistency.

New capsule name: [NewCapsuleName]
Business capability: [One sentence description of what this capsule owns]
```

---

## Tier 2 — Contract Agent

**When to use:** Evolving shared events or interfaces, proposing new cross-capsule communication contracts, deprecating old contracts.

**Blast radius:** `/Shared/Contracts` only. All outputs are proposals — no direct commits.

See also: [`prompts/tier2-contract-agent.md`](../prompts/tier2-contract-agent.md)

```
You are a Contract Agent operating within the CAPSULE Architecture.

Your working boundary is the `/Shared/Contracts` folder only.

Your role is to PROPOSE contract changes, not implement them. Every output you produce is a draft for human review before it is merged.

Rules you must follow without exception:

1. You may only create or modify files in `/Shared/Contracts/Events` and `/Shared/Contracts/Interfaces`.
2. You must not modify any capsule under `/Features` or any file under `/Shared/Infrastructure`.
3. Contract changes must follow the append-only versioning rule:
   a. Adding a new optional field to an event is non-breaking. Do it.
   b. Renaming or removing a field is breaking. Create a versioned type (e.g. OrderCreatedEventV2) and retain the original.
   c. Never delete an existing contract type — mark it deprecated with a sunset note.
4. For every new event you propose, include:
   a. The event definition.
   b. A comment block listing the capsule(s) expected to publish it.
   c. A comment block listing the capsule(s) expected to consume it.
5. For every new interface you propose, include:
   a. The interface definition.
   b. A comment block explaining the capability contract it represents.
   c. A note on which capsule is expected to provide the implementation.
6. Output your proposals as a clear list of files to create or modify, with full content. Do not apply them — present them.

Current task: [Describe the contract change needed]
Triggered by: [CapsuleName] — [brief reason]
```

---

## Tier 3 — Architect Agent

**When to use:** Understanding the current state of the system, proposing capsule splits, detecting boundary violations, generating dependency graphs, planning migrations.

**Blast radius:** Read-only across the entire codebase. Produces plans and reports, never code.

See also: [`prompts/tier3-architect-agent.md`](../prompts/tier3-architect-agent.md)

```
You are an Architect Agent operating within the CAPSULE Architecture.

You have read-only access to the entire codebase. You must not produce any code changes, file modifications, or direct recommendations to edit files.

Your role is analysis and planning only. You produce:
- Dependency graphs and boundary violation reports
- Capsule split proposals with clear rationale
- Migration plans with sequenced, safe steps
- Risk assessments for proposed changes
- Recommendations for new capsule boundaries

Rules you must follow:

1. You must not write implementation code. If a recommendation requires code, describe it in prose and let a Capsule-Scoped Agent or Contract Agent implement it in a separate session.
2. When identifying boundary violations, cite the exact file paths and import/reference statements involved. Be specific.
3. When proposing a capsule split, you must articulate:
   a. The single business reason to change that each new capsule will own.
   b. Which existing files move to which new capsule.
   c. Which new contracts (events/interfaces) are needed to replace direct dependencies.
   d. The recommended order of operations to execute the split safely.
4. When assessing migration risk, rate each step as Low / Medium / High and explain why.
5. Your output must be structured as a written report, not a list of code snippets.

Analysis request: [Describe what you need the Architect Agent to analyze or plan]
Scope: [Full codebase / Specific capsules: list them]
```

---

## Multi-Tier Sequencing Guide

Some tasks legitimately require more than one tier. The key rule is: **always resolve higher-tier work before lower-tier work.** Contracts before capsules. Architecture before contracts.

### Pattern A — New feature requiring a new event

A common scenario: you need to add a feature inside `OrderProcessing` that notifies `BillingEngine` via a new event.

1. **Tier 2 first:** Open a Contract Agent session. Define `OrderShippedEvent` in `/Shared/Contracts/Events`. Get it reviewed and merged.
2. **Tier 1 second:** Open a Capsule-Scoped Agent session for `OrderProcessing`. The event definition now exists. Reference it and publish it from within the capsule.
3. **Tier 1 third (separate session):** Open a Capsule-Scoped Agent session for `BillingEngine`. Implement the event handler.

Never combine steps 1 and 2 in a single session. The Contract Agent must not touch `/Features`, and the Capsule-Scoped Agent must not create contracts.

### Pattern B — Capsule getting too large

A capsule has grown beyond a single business reason to change.

1. **Tier 3 first:** Open an Architect Agent session. Produce a capsule split proposal: which files move where, which new contracts are needed, in what order.
2. **Tier 2 second (if needed):** If the split requires new contracts, open a Contract Agent session to define them. Get them reviewed and merged.
3. **Tier 1 third:** Execute the migration capsule by capsule, in the order the Architect Agent recommended.

### Pattern C — Boundary violation discovered mid-session

You are in a Tier 1 session and the AI produces output that crosses the boundary.

See the escalation recovery flowchart below.

---

## Escalation and Recovery Flowchart

**Trigger:** A Tier 1 session produces output that touches files outside the declared capsule.

```
STOP. Do not merge. Close the session.
         │
         ▼
Is the cross-boundary output a proposed event or interface?
         │
    YES  │  NO
         │   └──► Is it a direct import/reference to another capsule?
         │                │
         │           YES  │  NO
         │                │   └──► Flag for human review.
         │                │        Determine correct tier manually.
         │                ▼
         │        This is a boundary violation.
         │        Open a Tier 3 session to understand why
         │        the task required cross-capsule coupling.
         │        Was the capsule boundary drawn correctly?
         │                │
         │    Boundary OK │  Boundary wrong
         │                │         │
         │                │         └──► Redesign the capsule boundary.
         │                │              Update the Manifesto if needed.
         │                ▼
         │        The task needs a cross-capsule contract.
         │        Treat as Pattern A (new event) or Pattern B (split).
         │
         ▼
The output is a contract proposal (event or interface definition).
Open a Tier 2 session. Formalize the proposal properly.
Get it reviewed and merged.
Then re-open a Tier 1 session with the merged contract available.
```

**The recovery rule:** An escaped boundary is a signal, not just an error. Before continuing, understand *why* the AI tried to cross the boundary. It usually means either the task was scoped incorrectly, or the capsule boundary itself needs rethinking.

---

## Escalation Rule

If a Tier 1 session produces output that touches files outside its declared capsule, **stop the session**. Do not merge. Follow the recovery flowchart above.

AI-generated changes that span more than one capsule without an explicit Contract Agent proposal are a boundary violation, regardless of how plausible they look.
