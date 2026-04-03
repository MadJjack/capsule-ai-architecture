# Contributing to CAPSULE Architecture

Thank you for your interest in contributing. CAPSULE is an evolving set of conventions — real-world feedback, edge cases, and new patterns are what make it better.

---

## What Kind of Contributions Are Welcome

- **Real-world usage reports** — did the pattern work? Did it break down somewhere? Where?
- **Stack-specific examples** — the manifesto uses C#/.NET examples, but contributions showing CAPSULE applied in TypeScript, Python, Go, or other stacks are very welcome
- **New sections or patterns** — e.g., patterns for database migrations, multi-tenant capsules, testing strategies for specific stacks
- **Corrections** — if something in the manifesto is ambiguous, wrong, or misleading, open an issue
- **Tooling** — ESLint rules, Roslyn analyzers, dependency-cruiser configs, or other enforcement tooling that embodies CAPSULE's boundary rules

---

## What to Avoid

- Changes that weaken the boundary rules (making exceptions "just this once" is how coupling creeps in)
- Framework-specific opinions that would make the architecture less portable
- Additions that increase ceremony without solving a real problem

---

## How to Contribute

1. **Open an issue first** for anything non-trivial. Describe the problem or pattern you want to address before writing a PR.
2. **Fork and branch** — use a descriptive branch name (`add-typescript-examples`, `fix-versioning-lifecycle`, etc.)
3. **Keep PRs focused** — one concern per PR. Don't combine a documentation fix with a new pattern addition.
4. **Update the relevant doc** — if you add a new pattern, make sure it's referenced from the right section of `manifesto.md` or `agent-tiers.md`.

---

## Questions

Open an issue with the `question` label. There are no dumb questions about architecture.
