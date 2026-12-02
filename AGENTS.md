# Repository working agreements

## Calm Engineering

- Start new features with a GitHub issue. Use the issue's acceptance criteria to
  keep work to one complete slice on a focused branch.
- Keep domain rules and use cases in framework-free `src/Core`. WebApi and MCP
  translate at their boundaries and reuse existing behavior.
- Match verification to the change. Report what passed and what remains
  unverified. Commit, publish, or merge within the user's authorized scope.
- For a small documentation or maintenance change, use a lighter workflow when
  a separate issue adds no value.

## Where to look

- [AyShort — Learning React by Building](https://app.notion.com/p/40674d05d2f1812a9a18f61a01ff6bea)
  is the project Notion reference. Consult it when the task needs current project
  context, learning goals or decisions; report access gaps rather than guessing.
- [AyShort engineering guide](docs/engineering.md) covers design defaults,
  coding style and review expectations.
- [Local setup](README.md#run-locally) and the [technical guide](docs/technical-guide.md)
  cover startup and tests. Use the [MCP guide](docs/mcp.md) for MCP verification.
- For frontend work, read the [frontend working agreements](frontend/AGENTS.md).
  Consult the [frontend design brief](frontend/frontend-design.md) when changing
  the UI or an interaction.
- [Calm Engineering playbook](https://app.notion.com/p/42974d05d2f1816aa332e103fa137836)
  explains the cross-project philosophy. Consult it when revising the workflow
  or onboarding to the approach.
- Use [`deliver-slice`](.agents/skills/deliver-slice/SKILL.md) when asked to
  implement and verify an agreed GitHub issue.

## Git naming

- Do not include "Codex" (in any capitalization) in branch names or commit messages.
- Name branches and commits after the actual change, using the repository's existing
  conventions, such as `fix/browser-tab-title` or `feat/copy-short-link`.
- Follow this naming preference for all work in this portfolio repository.
