---
name: work-summary
description: Summarize what was done in T3 Code threads for one area (part of a game, a whole game, or everything) over a time range such as today, this week, last month, or since November 19, across every linked machine, at low token cost. Use for requests like "what did we do this week?", "summarize the help menu work since Monday", "write patch notes for this month", "compare this week with last week", "what's new since last time?", or to schedule a recurring summary. For unfinished work and decisions owed, use Thread Catch-Up instead.
---

# Work Summary

Report what got done, what changed, and what is still open for a scope and time range. The workflow is read-only for threads: do not settle, snooze, rename, message, or resume any thread, and do not open a delegated child's final result, which marks it delivered. It writes only its own state under `~/.ystack/work-summaries/` and any report file the user asks for.

[scripts/work_summary.py](scripts/work_summary.py) uses only the standard library and prints short lines. Run it with `python` (or `py -3`) from this skill folder. It reads this machine's threads through the `t3` CLI. If that CLI is missing or fails, use the T3 tools for this machine too.

## 1. Pin the scope and the range

- Range: run `range <words>` (for example `range this week`, `range since November 19`, `range 2026-11-01..2026-11-30`). It returns UTC `since` and `until` in the machine's local time zone. Weeks start on Monday. For "since last time", see step 6.
- Scope: everything, one or more projects, or an area inside a project. Run `areas list` first. A saved area gives its repository key, project titles, and keywords. Otherwise match the user's words to project titles, then to thread titles. If two readings would give different summaries, ask one short question. Otherwise proceed and state the reading in the header.

## 2. Cover every machine

- Call `t3_environment_links` once. Cover this machine plus every linked environment that is `reachable`. Name any unreachable machine as a gap in the footer. Do not try to relink it.
- Project IDs differ between machines. Match a project across machines by `repositoryIdentity.canonicalKey` from `t3_project_list` (pass `environmentId` for a remote machine). Match by title only when a project has no repository.
- This machine: run `threads --since S --until U --project ID=Title ...` with the matching project IDs (all of them for "everything") and `--exclude <current thread ID>`. Add `--grep word` for an area's keywords. It drops delegated child threads, whose work appears in their parent.
- Remote machines: page `t3_thread_list` with `environmentId` and `allProjects` (or `projectId`), newest first, `limit` 25. Stop paging at the first thread whose `updatedAt` is before `since`. Keep threads whose `createdAt` is before `until`. If a remote machine has more than about 30 candidate threads, consider handing just the gathering to that machine (step 8) instead of paging.
- A thread with `delegatedFrom` belongs to its originating thread. Report its work under the origin, not as separate work.
- For an area, also try `t3_thread_search` (with `environmentId` for each machine) when titles may miss it. The search is not exhaustive, so treat it as a supplement.

## 3. Keep only work inside the range

`updatedAt` also moves when a thread is settled, snoozed, or renamed. A thread marked `new` (created inside the range) needs no check. For an `older` thread, call `t3_thread_read` with `limit` 1, `maxCharsPerItem` 1, and `runLimit` 10 (add `environmentId` for a remote machine). Read `recentRuns` and keep only runs that completed inside the range, raising `runLimit` if every returned run is inside it. Drop the thread if no run is in range. A run that is still going counts as in progress.

## 4. Read as little as possible

- Run `cache-get --env <environmentId> --thread T ... --since S --until U` for all kept threads in one call. It lists the cached run numbers. Cached runs are final, so reuse them as written and read only the in-range runs that are missing.
- For runs not yet cached:
  - This machine: run `messages --thread T --from-run N`. It prints each run's request and final result. Raise `--max` only when it reports that earlier runs were not reached.
  - Remote machines: call `t3_thread_read` with `maxCharsPerItem` 600 and `limit` about twice the number of missing runs, paging back with `beforePosition` only until the earliest needed run. Use the first user message and the last assistant message of each run.
- Read a work log only for open items, and only on the machine that owns it: [Work Log](../work-log/SKILL.md)'s `scripts/log_path.py`. Skip remote logs.
- Never read tool activity or full transcripts for a summary. If something important is unclear, read that one run's final message in full rather than more runs.
- Write a one- or two-sentence outcome digest for each completed run you read: what changed or was decided, with commit or deploy evidence. Pipe them as JSON lines to `cache-put`, one line per run: `{"env":..., "thread":..., "title":..., "project":..., "run": N, "at": "<completedAt>", "text": ...}`. Leave running or interrupted runs uncached.
- With more than about 40 kept threads, read the 25 with the most in-range runs, and list the rest by title as smaller work.

## 5. Check what actually shipped

For each repository in scope, find its checkout on this machine (`workspaceRoot` with the same `canonicalKey`) and run `git --repo PATH --since S --until U --fetch`. Fetching updates only remote-tracking refs, so pushes from other machines appear. Commits on the main line count as shipped. Other branches count as in progress. For a GitHub repository, also run `github --repo owner/name --since S --until U` for merged PRs and deployment counts. Mark work as discussed or tried when a thread describes it but no commit, merged PR, or deploy confirms it. If no checkout exists here, rely on GitHub and the thread text, and say so. Unpushed work on another machine shows up only in that machine's threads.

## 6. "Since last time" and saved state

- Run `last-run get --scope "<scope>"` for the local record. Then check each reachable remote machine with `t3_thread_search` for `"Work summary"`, `limit` 5. Read the newest matching thread's latest assistant message with `maxCharsPerItem` 300 and take its `covered through` time. Use the latest time found. If there is none, ask the user for a start date.
- After every summary, run `last-run set --scope "<scope>" --until U`.
- Save an area when the user names one or confirms a mapping: `areas add --name N --repo <canonicalKey> --projects "A,B" --keywords "x,y" [--note ...]`. Then copy it to each reachable linked machine (step 8). Report any machine you could not update.

## 7. Write the summary

Start with one header line: `Work summary · <scope> · <local range> (covered through <until UTC>) · <machines>`. Then use these sections in order, omitting empty ones:

1. **Shipped**: finished work on the main line, live, or merged. Lead with player-visible changes.
2. **In progress**: started work that hasn't shipped yet, with its last known state.
3. **Decisions**: settled choices that later work depends on.
4. **Still open**: questions or approvals waiting on the user, numbered, plus parked items.
5. **Discussed only**: ideas or attempts with no commit or deploy behind them.

- Merge repeated threads about the same feature into one bullet. Link each bullet to its main thread with the link a T3 tool returned, or `t3-thread://v2/<environmentId>/<threadId>` for script-listed threads, plus PRs or the live app when relevant.
- For "everything" or several projects, group the sections by game, busiest first, and give each game a stats line: threads, runs, commits on main, PRs merged, deploys.
- Keep it short. Aim for 150–400 words for a week, more for a month only when the work warrants it. Write plainly, without process detail.
- End with up to three numbered next steps when they help, such as finishing an in-progress item. Start a new thread only after the user picks one. For a deeper look at open items, suggest Thread Catch-Up.

### Other formats on request

- **Patch notes**: player-facing changes that shipped only, written for players, grouped as New, Improved, and Fixed. Leave out internal tooling, analytics, and refactors.
- **Devlog or social post**: a short, honest first-person post built only from shipped or clearly labeled in-progress work. Show it as a draft and never post it anywhere.
- **Markdown file**: write the summary to the path from `report-path --label "<scope> <range>"`, or into a project's docs only when the user names that location. Link the absolute path.
- **Comparison**: summarize each period (the cache makes the second one cheap). Then give a small table of threads, runs, commits, PRs, and deploys per period and game, plus two or three sentences on what shifted.

## 8. Work on another machine

To copy a saved area, or to gather a large remote range cheaply, use `delegate_task` with `target.environmentId` set to that machine and the smallest suitable model. Call `orchestrator_capabilities` first if you have not yet in this thread. The brief names the skill folder (`~/.codex/skills/work-summary/` or wherever Work Summary is installed there) and gives the exact script commands to run. Ask for the output verbatim and no other changes. If Work Summary is missing there, report that the machine needs the Ystack install instead of improvising.

## 9. Scheduled summaries

Only when the user asks. Use `schedule_task` with a `fixed_time` schedule (for example Sundays at 20:00, `weekdays: [0]`), `bindToCurrentThread: false`, and `freshSession: true`, so every run posts into one dedicated thread. Use a prompt such as `Use $work-summary for everything since last time, across all linked machines.` Run it on the machine most often online, and tell the user it runs only while T3 is running there. Report the next run time.
