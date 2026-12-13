# Project skill preferences

Use the project-local `.agents/skills/ponytail/SKILL.md` for coding tasks, with **full** as the default level, unless the user explicitly changes or disables it. Codex invocation: `$ponytail full` (also `$ponytail lite`, `$ponytail ultra`, `$ponytail off`).

Keep every business requirement, acceptance criterion, validation rule, security property, accessibility requirement, and required test. Simplify the implementation, never the required behavior. Preserve existing architecture and reuse existing code where suitable. Do not interpret "smallest solution" as permission to omit required features or reduce scope.

Impeccable is installed at `.agents/skills/impeccable` (skill 4.13.2, engine 0.1.36). Invoke it with `$impeccable <command> [target]`. On Windows use `.agents/skills/impeccable/scripts/impeccable.cmd` for engine commands, keeping the working directory at the project root. Installation alone does not authorize init, document, redesign, or application edits; run those only when requested.

Impeccable was adapted from the user's Kiro skill backup by changing skill paths and Codex invocation examples only. The original backup and user configuration are unchanged. The local Windows engine was copied after checking SHA-256 against the bundled manifest. Provider-specific reviewer agents are not included in that backup; do not claim those named agents are installed. If a playbook requires one, follow its documented degraded reference when applicable or disclose the missing capability.

Impeccable's generated project hooks are in `.codex/hooks.json`. The user must review and approve them in Codex `/hooks` before automatic checks can run. The detector's built-in extension list does not include Razor `.cshtml`; do not claim automatic Razor coverage without explicitly configuring and verifying support.