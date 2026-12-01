---
name: deliver-slice
description: Implement and verify one agreed AyShort GitHub issue using the Calm Engineering workflow. Use for an implementation request with a defined outcome, including a request to prepare a slice for review. Exploratory discussions and review-only requests stand on their own.
---

# Deliver an AyShort slice

Use the repository's [working agreements](../../../AGENTS.md) and
[engineering guide](../../../docs/engineering.md). Use the issue for the
outcome, scope, and acceptance criteria. Consult a linked Notion decision
when it affects the work. Verify existing API contracts in the code.

1. If this is a new feature with no issue, identify or establish the issue
   within the user's authorized scope before implementing. An existing issue
   is enough. A small maintenance change can follow the repository's lighter path.
2. Identify one observable behavior and where it belongs. Inspect the active
   branch and working tree before changing files. Keep the slice separate from
   unrelated work. If the issue and the user's request differ materially, use
   the latest scope and surface the difference in the handoff.
3. Implement the smallest complete change. Reuse existing use cases and
   preserve callers' contracts. Choose checks based on what can break.
   Record what ran and what it proved. Call out any relevant gap.
4. Report the behavior, evidence, and material tradeoffs. If publication is
   authorized, use a focused commit and the PR template, link the issue, and
   check the resulting PR. Treat questions about publishing as discussion.

For work that will resume in another session, leave the issue or PR link,
the last verified result, and the next concrete action. A small single-session
slice can use the issue and review summary as its record.
