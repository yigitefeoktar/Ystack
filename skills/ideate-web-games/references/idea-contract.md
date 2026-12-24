# Idea Output and Selection Contract

## Default visible output

Show only three to five numbered ideas. Put the strongest first.

Use this shape:

```text
1. Working Title
Three to five sentences explaining the game.

2. Working Title
Three to five sentences explaining the game.
```

Each idea must make the game easy to imagine:

1. Open with the hook or player fantasy.
2. Explain what the player actually does moment to moment.
3. Describe the central decision, tension, or tradeoff.
4. Explain how a run develops, gains variety, or creates a reason to replay.
5. When useful, mention which foundation it reuses or what makes it distinct.

Use concrete situations rather than abstract labels. Prefer:

> Two populated planets are approaching transfer range, but one will be destroyed in twelve seconds. The player must decide whether to evacuate it immediately or spend the only orbit-skip ability to create a route that might save both colonies.

Avoid:

> This concept has strong decision depth and good engagement potential.

Do not add an introduction, conclusion, table, scorecard, assumptions section, effort estimates, research notes, monetization section, rejected ideas, or prototype handoff unless the user asks. Do not put all details into semicolon-heavy sentences merely to satisfy the sentence limit.

## Existing-game evaluation output

In `evaluate-game` mode, keep the same numbered-list format:

1. List the current game first. Give a concise verdict such as `strong`, `promising but unproven`, `needs a central revision`, or `better as a mode`, then explain the hook, actual play, strongest quality, and main conceptual risk.
2. List the strongest revision direction as the next idea.
3. Add one or two sequel, spin-off, mode, or alternative directions only when they are credible.

Judge the idea separately from its execution. A strong idea can have a weak prototype, and a polished prototype can have a weak central idea.

## Hidden filtering notes

Before writing, ensure every visible idea has:

- a clear player objective;
- repeated player actions;
- at least one meaningful decision or skill;
- a credible failure, victory, or session end;
- enough progression or changing circumstances for several repetitions;
- PC and mobile control intent;
- a player-visible distinction from its closest neighbour; and
- a plausible small prototype.

Keep this reasoning hidden unless the user requests it.

## Detailed contract after selection

After the user selects an idea, define:

- stable ID and working title
- immutable one-sentence hook
- player fantasy
- foundation to reuse, or `new`
- defining mechanic
- primary objective and win/failure conditions
- three-to-six-step core loop
- repeated player decisions and intended tradeoff
- session progression and return hook
- PC controls and mobile controls
- distinctiveness from the closest portfolio game and market neighbour
- deliberately narrow prototype scope
- reused, changed, disabled, and new systems
- engagement and monetization hypotheses
- effort ranges and confidence when requested or supported
- content, technical, operating, population, and market risks
- hard-gate results
- cheapest disproof experiment and kill criterion

Do not leave implementation-blocking rules unresolved in a selected handoff.

## Formal decision artifact

When the user requests a saved or formal decision, store it in `ideation/idea-decision.json` with:

- `schema_version`
- `status`
- `mode`
- `objective`
- `platform_research`
- `portfolio_snapshot`
- `assumptions`
- `candidates`
- `ranking`
- `selection`
- `prototype_handoff`

Never record user approval that did not occur.

## Prototype handoff

After selection, include:

- selected candidate ID
- immutable hook
- prototype question
- complete core rules
- foundation and keep/change/disable/add reuse map
- representative environment or map
- minimum content variety
- PC/mobile control intent
- success observations
- kill or revise observations
- explicit exclusions
- unresolved non-core choices

The handoff is design input, not evidence that implementation or testing occurred.
