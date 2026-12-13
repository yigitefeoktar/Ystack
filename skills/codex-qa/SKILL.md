---
name: codex-qa
description: Run focused interactive browser or desktop QA with Codex. Use when requested or when verification needs meaningful computer interaction. In Claude Code on T3 Code, hand the interactive checks to GPT-6.2 Sol. Keep routine automated tests with the assistant doing the work.
---

# Codex QA

Keep the project's usual checks and release requirements. Use this workflow for interactions that add evidence, such as a multi-step game flow, touch controls, audio playback, or a bug that appears only in a running app.

## Choose who runs the checks

- **Codex** runs the relevant interactive checks directly, subject to the current host's browser and computer-use rules. When a check fails, inspect the relevant code or logs to identify the cause or plausible causes.
- **Claude Code in T3** runs routine automated checks as usual and hands the interactive checks to one Codex worker using T3's `delegate_task`. Follow the current tool contract. Before the first delegation in a thread, use `orchestrator_capabilities` to find the Codex instance and select `gpt-6.2-sol` explicitly. Use the shared checkout when the worker needs the exact local code or build. If the model, delegation, or required interaction tool is unavailable, report the affected check as unverified. Claude does not take over interactive testing or silently switch providers or models.

## Brief and result

Give the worker only the target URL or app, the revision or local changes it should test, the scenarios and expected results, and the checks already run. Include any required device or input mode and any limits on app state. Ask for testing and diagnosis. The worker can reproduce an issue and read the relevant code, and the assistant that owns the task handles fixes. Keep the test and any app-side actions within the user's scope.

When a project guide sets an expectation the worker should check, include the specific section or excerpt in the brief. If a finding changes an open item's status or next action, the working thread records it in its [Work Log](../work-log/SKILL.md) when that workflow applies. A QA finding describes observed behavior. The working thread owns guide edits for decisions about intended behavior.

Use the most direct reliable interaction. Prefer targeted observations and snapshots, and save screenshots or video only when they substantiate a finding or the user asks. Stop once the required scenarios have enough evidence.

Return what passed, what failed, and what was blocked. For each failure, give the shortest reproduction, expected and observed behavior, and a file or line reference when available. Label a possible cause as a hypothesis until verified.

One focused pass is usually enough. After a fix, recheck the affected behavior only if the first evidence or existing checks are insufficient. In T3, use a fresh delegation for a recheck and follow the returned `next` without polling. Send the prior finding and what changed. Widen coverage when the project, user, or evidence requires it.

The single-worker handoff and focused rechecks are adapted from [tstack's sol-loop](https://github.com/t3dotgg/tstack/blob/main/skills/sol-loop/SKILL.md).
