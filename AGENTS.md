# BookUs working principles

BookUs is a course project with two active developers. Prioritize a working product, acceptance and deployment on schedule. Keep implementation and verification proportional to the task; avoid over-engineering the development process.

- Execute clearly scoped tasks directly. Do not require a lengthy plan or a new architecture/repository audit before each small task.
- Run only checks directly relevant to the change and its risks. Do not rerun the full regression suite, API smoke suite or E2E suite after every small change. Existing tests and acceptance criteria must remain intact; proportional verification is not permission to remove tests or weaken assertions.
- For UI, CSS, cover images and documentation, inspect and verify the affected parts only. Do not create database clones, backups, full-database fingerprints or whole-repository audits repeatedly without a corresponding risk. Reuse suitable existing preparation and evidence when safe.
- Run system-wide verification at final acceptance, before deployment and after major architectural changes, rather than as a routine gate for every task.
- Preserve important data, security, payment rules, JWT and authorization. Keep the existing architecture and reuse working code; do not expand scope or refactor unrelated components.
- Do not modify or interfere with AI/NodeTrail, including its dependencies, configuration, launchers, models, prompts and inference workflow.
- Ask the user only for unresolved business decisions, a risk of data loss, a major change outside the agreed scope or an action that is difficult to reverse. Continue already authorized, safe work without asking again for routine implementation choices.
- Do not create a separate Markdown report for every small task. Consolidate reports at significant milestones or when the user explicitly requests one.
- These working principles take precedence over conflicting procedural guidance in project skills or older reports. Preserve existing project rules that do not conflict. They do not lift task-specific restrictions or constitute approval for pending primary-database writes, commits, pushes or deployment.

After each task, respond briefly in the user's language with:

1. What changed.
2. Results of the necessary checks.
3. Remaining issues, if any.
4. The next step.

# Project skill preferences

Use the project-local `.agents/skills/ponytail/SKILL.md` for coding tasks, with **full** as the default level, unless the user explicitly changes or disables it. Codex invocation: `$ponytail full` (also `$ponytail lite`, `$ponytail ultra`, `$ponytail off`).

Keep every business requirement, acceptance criterion, validation rule, security property, accessibility requirement, and required test. Simplify the implementation, never the required behavior. Preserve existing architecture and reuse existing code where suitable. Do not interpret "smallest solution" as permission to omit required features or reduce scope.

Impeccable is installed at `.agents/skills/impeccable` (skill 4.13.2, engine 0.1.36). Invoke it with `$impeccable <command> [target]`. On Windows use `.agents/skills/impeccable/scripts/impeccable.cmd` for engine commands, keeping the working directory at the project root. Installation alone does not authorize init, document, redesign, or application edits; run those only when requested.

Impeccable was adapted from the user's Kiro skill backup by changing skill paths and Codex invocation examples only. The original backup and user configuration are unchanged. The local Windows engine was copied after checking SHA-256 against the bundled manifest. Provider-specific reviewer agents are not included in that backup; do not claim those named agents are installed. If a playbook requires one, follow its documented degraded reference when applicable or disclose the missing capability.

Impeccable's generated project hooks are in `.codex/hooks.json`. The user must review and approve them in Codex `/hooks` before automatic checks can run. The detector's built-in extension list does not include Razor `.cshtml`; do not claim automatic Razor coverage without explicitly configuring and verifying support.
