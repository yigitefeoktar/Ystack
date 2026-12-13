---
name: thread-catch-up
description: Give a read-only recap of unfinished work, open discussions, and decisions or approvals the user owes. Use for "catch me up," "where did we leave off?", or a clear request to recap the current thread, another identified thread, or a project.
---

# Thread Catch-Up

Help the user resume a messy conversation in one short reply. Default to the current thread. A recap is read-only. Leave work, files, app state, and thread state as you found them. Do not resume, settle, archive, send, answer pending requests, approve actions, or start work as part of the recap.

## Recover open topics

- Start with the visible conversation. Identify distinct topics and merge repeated updates about the same work. Follow each topic through its latest decision, result, or interruption. A newer request alone does not close an earlier one.
- In T3 Code, use the trusted current thread ID when known, or get it from a small `t3_thread_list` result. Use `t3_thread_read` for the target and page backward only as far as needed to resolve gaps. For the current thread, ignore the recap turn itself when judging active work. Use `t3_pending_request` with `list` and `read` to verify open UI questions. The question list does not include approvals. Mention an approval only when the available state shows it is still pending.
- If [Work Log](../work-log/SKILL.md) is installed and the target has a saved log, read it for earlier open topics. Reconcile it with newer messages and current activity. Follow newer verified decisions and include open items you find outside the log. Page back when a reference to earlier work or the requested time range leaves a material gap. Note gaps you cannot verify and cite the log when useful. A missing log is fine.
- For an explicit project catch-up, use the verified project ID to find its saved logs and relevant top-level threads. Merge duplicates by topic and follow handoffs to the current owner. Check recent thread evidence for work that needs the user or is marked active. Include relevant recent threads without logs when available. Treat unchecked entries as last known and label material coverage gaps.
- Use the parent thread's available activity and task metadata for background work. Reading a child's final result may mark it delivered, so leave child results alone during a read-only recap. If the host lacks history or pending-request tools, use the context you have and flag any material gaps. Do not guess a thread ID or read raw session storage.
- Distinguish running work, paused work, open discussion, and work blocked by a decision or external dependency. Label stale or unclear status as last known or unverified. Drop answered questions and finished, cancelled, or superseded work from the open lists. Mention a past decision or result only when it explains a remaining item.

## Give the recap

- **Needs you now.** Put questions and actions that unblock work first, in dependency order. For independent items, use the original discussion order. Merge duplicate asks. Number the actionable questions in one list, name the topic in each, and give a plain recommendation where helpful. Surface confirmed approvals separately as actions to take in the interface. If nothing needs the user, say so up front.
- **Still moving.** Use brief bullets for active work and what it is waiting for. Distinguish a job in progress from a next action that has yet to start.
- **Paused or open.** List unfinished work, unresolved discussions, and external blockers. Use dependency order when relevant and otherwise the order the topics came up. Include the last decision and the next step when known.
- End with one suggested next step if it adds something. Omit empty sections except the lead when no input is needed. Include relevant evidence links when they help the user act. A reply such as "1, keep the icons" answers question 1.

The short recap and concrete next step are inspired by [tstack's catch-up skill](https://github.com/t3dotgg/tstack/blob/main/skills/catch-up/SKILL.md).
