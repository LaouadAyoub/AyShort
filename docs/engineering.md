# Calm Engineering in AyShort

Make the behavior clear, give the implementer room to choose how, and verify
what a caller depends on. This is the repository companion to the [Calm
Engineering playbook](https://app.notion.com/p/42974d05d2f1816aa332e103fa137836).
Consult the playbook when changing how we work or carrying the approach to a
new project. The code, issue, and local docs supply the facts for an AyShort slice.

## From issue to review

1. **Agree on the outcome.** Start a new feature with a GitHub issue. Include
   observable acceptance criteria and link a relevant decision when needed.
2. **Work on a focused branch.** Read the nearby guidance, existing code and
   tests. Keep the change to one complete behavior. Make ordinary implementation
   decisions within the agreed scope and raise choices that change the outcome.
3. **Verify the behavior.** Use the smallest check that gives reliable evidence
   for each material risk. Record what you ran, what you observed, and any gaps.
4. **Publish and review when authorized.** Use the PR template, link the issue,
   and use `Closes #<number>` when the PR delivers the issue. Review the diff
   against the acceptance criteria. Separate blockers from follow-ups and
   optional style suggestions. Merge after required checks and review.

The issue-first rule applies to features. Small maintenance changes can use a
lighter path. The choice of design, test level, and file layout is a judgment
call within the project boundaries.

## Architecture and coding defaults

- **Core owns business behavior.** `src/Core` contains domain rules, use cases,
  and ports. Keep framework and infrastructure dependencies in
  `src/Adapters`. WebApi maps HTTP requests to use cases. The standalone MCP
  host exposes MCP tools and calls WebApi over REST for link creation. React
  uses the REST contract. Confirm contracts in the code before changing a caller.
  See the [architecture notes](02-architecture.md) and [MCP guide](mcp.md).
- **Names and flow should carry meaning.** Distinguish `destinationUrl` from
  `shortUrl`. Keep validation, branching, writes, and failure paths easy to
  trace. Follow nearby formatting and naming. Comments are most useful for
  constraints or decisions a reader cannot infer from the code.
- **C# types should help the reader.** Use inference when the type is evident
  and an explicit type when it clarifies the contract or next operation. Model
  absence with nullable types. For async I/O, forward cancellation where
  supported and consider whether a timeout leaves the outcome of a write unknown.
- **TypeScript describes the contract.** Type props and API boundaries, infer
  obvious locals, and check the shape of external data at runtime before using
  it. In React, give state one owner, derive values when possible, and use
  effects for synchronization with external systems. See
  [frontend working agreements](../frontend/AGENTS.md) for implementation and
  verification guidance. Consult the [frontend design brief](../frontend/frontend-design.md)
  when changing visuals or interactions.
- **Extract structure when it pays for itself.** An abstraction should make
  behavior easier to understand, keep an important boundary intact, or improve
  verification. When a different approach serves the task better, use it and
  explain the tradeoff. Keep formatting changes focused on the lines being changed.

## Evidence for a PR

| What changed | Start with |
| --- | --- |
| Domain or use case | A focused unit test for the changed rule or failure case. See the [backend test guide](technical-guide.md). |
| REST contract or persistence | An integration check against the dedicated local test database. Exercise the status, response and relevant failure behavior. See the [backend test guide](technical-guide.md). |
| MCP behavior | A discovery and tool-call check against local hosts, including the result a caller depends on. See the [MCP guide](mcp.md). |
| React UI or API client | The relevant frontend tests, lint and build. Exercise the changed interaction in the browser when behavior or accessibility changed. See the [frontend guide](../frontend/README.md). |
| Documentation or workflow | Check links, commands and claims against the implementation. For a new executable command, run it when possible. |

Use the [README local setup](../README.md#run-locally) to start the API and
its dependencies. Compare local verification with the
[CI workflow](../.github/workflows/ci.yml) and report any relevant check that
still needs a manual run. [PR #44](https://github.com/LaouadAyoub/AyShort/pull/44)
shows the distinction: backend CI passed and a separate local MCP check created
a link and confirmed its redirect. A base URL review note became a follow-up.
