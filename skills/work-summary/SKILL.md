---
name: work-summary
description: Accurately summarize what was done in T3 Code threads for one area (part of a game, a whole game, or everything) over a time range such as today, this week, last month, or since November 19, across every linked machine, without wasted tokens. Use for requests like "what did we do this week?", "summarize the help menu work since Monday", "write patch notes for this month", "compare this week with last week", "what's new since last time?", or to schedule a recurring summary. For unfinished work and decisions owed, use Thread Catch-Up instead.
---

# Work Summary

Report what got done, what changed, and what is still open for a scope and time range. The workflow is read-only for threads: do not settle, snooze, rename, message, or resume any thread. It writes only its own state under `~/.ystack/work-summaries/` and any report file the user asks for.

## Accuracy comes first

- Save tokens only in ways that lose nothing: skip tool activity and full transcripts, reuse cached digests, and let the script drop JSON overhead. Never skip a relevant thread or run, shorten source text, or cap the summary's length to save tokens.
- Every claim must trace to a thread message, a commit, a merged PR, or a deploy record. Say "reported" when only the thread text supports it, and mark anything you could not check.
- Name every gap in the footer: unreachable machines, missing checkouts, failed GitHub lookups, or runs you could not read.

[scripts/work_summary.py](scripts/work_summary.py) uses only the standard library. Run it with `python` (or `py -3`) from this skill folder. It reads this machine's threads through the `t3` CLI and prints full message text. If that CLI is missing or fails, use the T3 tools for this machine too.

## 1. Pin the scope and the range

- Range: run `range <words>` (for example `range this week`, `range since November 19`, `range 2026-11-01..2026-11-30`). It returns UTC `since` and `until` in the machine's local time zone. Weeks start on Monday. For "since last time", see step 6.
- Scope: everything, one or more projects, or an area inside a project. Run `areas list` first. A saved area gives its repository key, project titles, and keywords. Otherwise match the user's words to project titles, then to thread content. If two readings would give different summaries, ask one short question. Otherwise proceed and state the reading in the header.

## 2. Find every candidate thread on every machine

- Call `t3_environment_links` once. Cover this machine plus every linked environment that is `reachable`. List any unreachable machine as a gap.
- Project IDs differ between machines. Match a project across machines by `repositoryIdentity.canonicalKey` from `t3_project_list` (pass `environmentId` for a remote machine). Match by title only when a project has no repository.
- This machine: run `threads --since S --until U --project ID=Title ...` with the matching project IDs (all of them for "everything") and `--exclude <current thread ID>`. It lists every thread active in the range. `--grep word` only flags title matches. It never drops a thread.
- Remote machines: page `t3_thread_list` with `environmentId` and `allProjects` (or `projectId`), newest first. Stop paging only at the first thread whose `updatedAt` is before `since`. Keep threads whose `createdAt` is before `until`.
- For an area inside a project, titles are not enough. Treat every in-range thread of the area's projects as a candidate, and decide relevance from its requests and results in step 4. Also run `t3_thread_search` with the area's words on each machine to catch threads in other projects, such as `No project`. The search is not exhaustive, so it supplements the project lists.
- Delegated work: a thread with `delegatedFrom`, or one the script flags `child of <id>`, belongs to its origin or parent thread. Report it there, not as separate work. Read a child's messages only when the parent's results do not explain what the child did, and only when the parent has no active run. Reading a child's final result can mark it delivered to a waiting parent.

## 3. Keep exactly the runs inside the range

`updatedAt` also moves when a thread is settled, snoozed, or renamed, so activity in the range is decided by run times. The script marks a thread `inside` when it was created and last updated within the range, so all its runs count. For a thread marked `check`, and for remote threads that were not both created and last updated in the range, call `t3_thread_read` with `limit` 1, `maxCharsPerItem` 1, and `runLimit` 50 (add `environmentId` for a remote machine). Keep the runs whose `completedAt` falls in the range, plus a still-active run that started inside it. Drop the thread if no run qualifies. Note the first and last qualifying run numbers. If all 50 returned runs qualify and the thread has more runs, find where the range starts from the message `updatedAt` times in a `t3_thread_read` messages view.

## 4. Read every qualifying run in full

- Run `cache-get --env <environmentId> --thread T ... --since S --until U` for all kept threads in one call. It lists the cached run numbers. Cached digests are final and complete, so reuse them and read only the missing runs.
- This machine: run `messages --thread T --from-run A --to-run B`. It prints every user request and automatic trigger in each run, plus the run's final result, all in full. It flags runs it could not find. Add `--all-assistant` for runs with no final report, runs that failed or were interrupted, runs whose final message points back to earlier messages, or runs whose result is too thin to tell what changed. Unfinished runs show their progress automatically.
- Remote machines: call `t3_thread_read` with `maxCharsPerItem` 20000 and page back with `beforePosition` until the first qualifying run. Continue any cut-off item with `itemId` and `textOffset`. Use every user message in each run and the last assistant message, applying the same progress rule.
- Read the thread's work log for open items when it is on this machine: [Work Log](../work-log/SKILL.md)'s `scripts/log_path.py`. Remote logs are not reachable, so take open items from those threads' messages.
- Do not read tool activity for a summary. Instead, check claims against git and GitHub in step 5.
- For each completed run you read, write a complete digest: every concrete change, decision, number, commit, deploy result, and open question in that run, written from the full text. Length follows content. Pipe the digests as JSON lines to `cache-put`, one line per run: `{"env":..., "thread":..., "title":..., "project":..., "run": N, "at": "<completedAt>", "text": ...}`. Leave running, failed, or interrupted runs uncached so they are read again next time.
- For a large range, work in batches of threads and cache after each batch so progress is kept. Read every kept thread. When a format needs more detail than a digest holds, such as patch notes or a specific question, reread the source runs.

## 5. Check what actually shipped

For each repository in scope, find its checkout on this machine (`workspaceRoot` with the same `canonicalKey`) and run `git --repo PATH --since S --until U --fetch`. It lists every commit. Fetching updates only remote-tracking refs, so pushes from other machines appear. Commits on the main line count as shipped. Other branches count as in progress. For a GitHub repository, also run `github --repo owner/name --since S --until U`. It lists merged PRs and deployments, and checks the final state of every production deploy. Match thread claims to this evidence:

- **Shipped**: confirmed by a commit on main, a merged PR, or a successful production deploy.
- **In progress**: commits on other branches, or work the thread describes as unfinished.
- **Discussed only**: described in a thread, with no commit, PR, or deploy behind it.

If no checkout exists here, use GitHub and the thread text, and say which repositories were checked only that way. If GitHub lookups fail, say that PR and deploy counts are unknown rather than zero. Unpushed work on another machine appears only in that machine's threads.

## 6. "Since last time" and saved state

- Run `last-run get --scope "<scope>"` for the local record. Then check each reachable remote machine with `t3_thread_search` for `"Work summary"`, `limit` 5. Read the newest matching thread's latest assistant message with `maxCharsPerItem` 300 and take its `covered through` time. Use the latest time found. If there is none, ask the user for a start date.
- After every summary, run `last-run set --scope "<scope>" --until U`.
- Save an area when the user names one or confirms a mapping: `areas add --name N --repo <canonicalKey> --projects "A,B" --keywords "x,y" [--note ...]`. Then copy it to each reachable linked machine (step 8). Report any machine you could not update.

## 7. Write the summary

Start with one header line: `Work summary · <scope> · <local range> (covered through <until UTC>) · <machines>`. Then use these sections in order, omitting empty ones:

1. **Shipped**: finished work confirmed on main, live, or merged. Lead with player-visible changes.
2. **In progress**: started work that has not shipped, with its last known state.
3. **Decisions**: settled choices that later work depends on.
4. **Still open**: questions or approvals waiting on the user, numbered, plus parked items.
5. **Discussed only**: ideas or attempts with no commit or deploy behind them.

- Cover every distinct outcome. Merge only true duplicates, such as several threads about one feature. Put small changes in a compact list instead of leaving them out. Length follows the amount of work. Keep the wording plain and leave out process detail.
- Link each item to its main thread with the link a T3 tool returned, or `t3-thread://v2/<environmentId>/<threadId>` for script-listed threads, plus PRs or the live app when relevant.
- For "everything" or several projects, group the sections by game, busiest first, and give each game a stats line: threads, runs, commits on main, PRs merged, production deploys. Take each number from the data, never estimate one.
- End with a footer listing any gaps, then up to three numbered next steps when they help. Start a new thread only after the user picks one. For a deeper look at open items, suggest Thread Catch-Up.

### Other formats on request

- **Patch notes**: player-facing changes confirmed as shipped, written for players, grouped as New, Improved, and Fixed. Leave out internal tooling, analytics, and refactors. Check each note against the source run, not only the digest.
- **Devlog or social post**: a short, honest first-person post built only from shipped or clearly labeled in-progress work. Show it as a draft and never post it anywhere.
- **Markdown file**: write the summary to the path from `report-path --label "<scope> <range>"`, or into a project's docs only when the user names that location. Link the absolute path.
- **Comparison**: summarize each period with the same method (the cache makes the second one cheap). Then give a table of threads, runs, commits, PRs, and deploys per period and game, plus a few sentences on what shifted.

## 8. Work on another machine

To copy a saved area, or to gather a large remote range there with its own `t3` CLI, use `delegate_task` with `target.environmentId` set to that machine. Call `orchestrator_capabilities` first if you have not yet in this thread. The brief names the skill folder (`~/.codex/skills/work-summary/` or wherever Work Summary is installed there) and gives the exact script commands. Ask for the complete output verbatim, with no summarizing, and no other changes. If Work Summary is missing there, report that the machine needs the Ystack install instead of improvising.

## 9. Scheduled summaries

Only when the user asks. Use `schedule_task` with a `fixed_time` schedule (for example Sundays at 20:00, `weekdays: [0]`), `bindToCurrentThread: false`, and `freshSession: true`, so every run posts into one dedicated thread. Use a prompt such as `Use $work-summary for everything since last time, across all linked machines.` Run it on the machine most often online, and tell the user it runs only while T3 is running there. Report the next run time.
