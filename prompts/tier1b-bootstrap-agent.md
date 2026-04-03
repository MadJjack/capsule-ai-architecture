# Tier 1b — New Capsule Bootstrap Agent Prompt

**When to use:** Creating a brand new capsule from scratch. This is distinct from feature work inside an existing capsule — a new capsule has no conventions to follow yet, so the agent needs explicit scaffolding instructions.

**Blast radius:** The new capsule folder under `/Features/[NewCapsuleName]` plus a registration entry in the host application.

---

Copy the prompt below and paste it as the opening system context of your AI coding session. Fill in `[NewCapsuleName]` and `[Business capability]` before sending.

---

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
