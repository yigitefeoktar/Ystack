---
name: work-log
description: Keep a compact Markdown work log for a thread and maintain linked project guides for durable decisions. Use when asked to track or park work, when substantial open topics overlap, on a handoff that needs context, or when an accepted project decision belongs in a shared guide.
---

# Work Log

Use one private Markdown log per tracked thread and one project guide per important topic. Apply only the parts relevant to the task.

## Find the thread log

- Use the verified thread and project IDs. In T3 Code, take the project ID from the target thread metadata. Use the exact IDs even if a chat or checkout is renamed. If the host cannot supply a stable thread ID, keep the open items in the conversation and continue any in-scope guide edits.
- Run [scripts/log_path.py](scripts/log_path.py) from this skill with `--project "<project ID>" --thread "<thread ID>"`. Omit `--project` for a verified standalone thread. For project catch-up, `--project` alone returns that project's log directory. The locator only prints a path under `~/.ystack/work-logs/`, shared by agents running as the same local user. Readers leave a missing file missing.

## Maintain the thread log

- Start a log when asked to track or park work, when a second substantial topic overlaps unfinished work, or when a handoff needs ongoing context. Create it on the first write. The working thread owns its log. A handoff can leave a link to the new owning thread and a short record of what's being handed over.
- Record the thread title and link when available, the goal if needed, and short entries for current topics. An entry needs its latest meaningful decision or result, status, and next action with owner. Date material updates and include links to guide sections, evidence, or related threads when useful. Keep pending options distinct from accepted decisions, and work awaiting review distinct from work already live.
- Update entries in place when something material changes, including decisions, blockers, handoffs, and a parked item's return to active work. Keep stable names and preserve existing item numbers the user refers to. A new topic does not close an earlier one. Remove resolved or superseded entries once they no longer explain open work.
- When several open decisions or deferred tasks are worth keeping visible, end the substantive reply with a short **Open items** list and a link to the thread log's absolute path, immediately before any app URL footer. Use the entries from the updated file. Put decisions the user can act on now first and label deferred items as parked. If the full backlog is long, show the most relevant entries and link to the rest. Keep the reply's normal format and follow its rules for numbered questions.

## Maintain project topic guides

- Look for the existing Markdown guide that owns an important topic. Edit it when an in-scope decision changes the expected behavior. Create a focused guide in the project's usual documentation location when a durable topic lacks a home. Make these edits as ordinary project work. Include related guide edits in the same commit when committing the change is already within scope, under the project's usual Git workflow.
- Give each settled rule one home. Use relative links between project guides. In the thread log, name the guide's repository path and section so a different checkout can find it, and link to the file when its location is known. Add a new guide to the existing docs index when useful. Keep the text proportional to the topic. Replace superseded rules with the latest verified decision and keep the rationale only when it helps future work. When the guide and implementation differ, record the intended behavior and observed status accurately.
- The thread log holds open decisions and follow-ups. Project guides hold reusable decisions. Keep private log files and private chat links out of published repositories.
