---
name: ideate-web-games
description: Generate concise, gameplay-first browser-game ideas for CrazyGames while internally filtering for development efficiency, originality, engagement, PC/mobile fit, monetization structure, maintenance risk, and reusable foundations. Use when Codex must suggest the next game, create distinct variations from an existing shooter, strategy, puzzle, or other codebase, improve or compare concepts, find portfolio gaps, or evaluate how strong an existing game idea is. By default show only three to five numbered ideas with a few concrete sentences about each; perform formal ranking and prototype handoff only after the user selects an idea or requests deeper analysis.
---

# Ideate Web Games

## Target outcome

Give the user a short list of game ideas they can immediately imagine playing. Optimize internally for expected long-term portfolio profit per development week, but make the visible response about the games rather than the analysis.

Do not build, prototype, or publish until the user selects an idea and asks to continue.

## Read the required references

Always read:

- [economic-ranking.md](references/economic-ranking.md) before filtering ideas.
- [idea-contract.md](references/idea-contract.md) before responding.

Read [portfolio-learning.md](references/portfolio-learning.md) when existing games, production history, launch results, analytics, revenue, or maintenance evidence are available.

## Operating modes

- `next-game`: default; suggest the strongest next games for the portfolio.
- `foundation-ideas`: suggest distinct games that reuse a named codebase or genre foundation.
- `portfolio-gap`: suggest games that fill a missing audience, genre, production role, or risk category.
- `improve-idea`: produce stronger versions of one incomplete concept.
- `compare`: order and briefly explain concepts the user already has.
- `wildcard`: produce more unusual ideas within the development budget.
- `evaluate-game`: assess an existing game idea or playable game and suggest the strongest directions for it.
- `learn`: update portfolio assumptions from released-game evidence.
- `audit`: inspect an existing formal ideation decision without changing it unless asked.

## Stage A: generate the visible shortlist

1. Inspect accessible repositories, foundations, prior ideas, portfolio evidence, and relevant current state. Do not ask for information that can be discovered safely.
2. Establish the user's important constraints. Ask only when an answer would materially change the kinds of games suggested; otherwise state no preliminary questionnaire and continue.
3. When generating from scratch, create at least fifteen rough possibilities internally. Vary the player objective, repeated action, information, spatial rules, resources, timing, tradeoffs, progression, opposition, and ending.
4. Perform a limited current-market check. Use at most two focused search batches for an ordinary shortlist: one for current platform constraints when needed and one for the closest neighbours of likely finalists. Stop when there is enough evidence to remove obvious clones; do not map the entire catalogue.
5. Apply the gates in [economic-ranking.md](references/economic-ranking.md) internally. Remove ideas that are unclear, shallow, derivative, content-heavy, unsuitable for PC/mobile, operationally unrealistic, too expensive to test, or better expressed as a mode.
6. Select the strongest three to five ideas. Order them from strongest to weakest unless the user asks for categories or randomness.
7. Respond only with the numbered ideas in the short format defined by [idea-contract.md](references/idea-contract.md). Do not expose the hidden scorecard, research log, estimates, assumptions, rejected ideas, or prototype handoff unless requested.
8. Do not create ideation files or run formal validation during this initial shortlist unless the user explicitly requests a saved decision artifact.

## Evaluate an existing game

In `evaluate-game` mode:

1. Inspect the description, repository, running game, player evidence, and metrics that are actually available.
2. Separate the strength of the underlying idea from the quality of its current execution.
3. Treat missing play evidence as uncertainty; do not infer that the game is enjoyable because the code works.
4. List the current concept first with a concise verdict, then list the strongest revision, sequel, spin-off, or mode directions as additional ideas.
5. Use `prototype-web-games` in `audit` mode alongside this skill when the user asks to test the actual playable execution. Use `ship-web-games` only to judge release readiness.

## Stage B: expand a selected idea

After the user selects an idea or explicitly requests deeper analysis:

1. Complete the detailed candidate contract in [idea-contract.md](references/idea-contract.md).
2. Define the hook, complete core rules, player decisions, progression, PC/mobile controls, prototype scope, foundation reuse map, risks, cheapest disproof test, and kill or revise conditions.
3. If current market or platform facts affect the decision, record official sources and distinguish them from inference.
4. If file creation is in scope and ideation artifacts are absent, run:

   `python <skill-dir>/scripts/scaffold_ideation.py <project-root> --mode <mode>`

5. Complete `ideation/idea-decision.json` and, for a formal saved decision, run:

   `python <skill-dir>/scripts/validate_ideation.py <project-root> --strict`

6. Produce a structured handoff to `prototype-web-games`. Invoke that skill only when the user asks to build or explicitly continue into prototyping.

## Internal economic rules

- Optimize gameplay and Full Launch potential before ad volume.
- Prefer loops that teach themselves quickly, support useful sessions, create repeated decisions, and contain natural breaks.
- Treat rewarded ads as optional value, not as a substitute for good gameplay.
- Penalize large content requirements, fragile networking, empty-lobby risk, server cost, moderation, and recurring live-ops work.
- Reward meaningful code reuse and future foundation value, but require a player-visible difference in objective, decisions, match development, or success conditions.
- Do not invent revenue, acceptance probability, competitor performance, development speed, or market demand.
- Use ranges and confidence only in hidden reasoning or requested deeper analysis.

## Integrity and scope

- Do not call an idea fun, original, profitable, or likely to reach Full Launch as an established fact.
- Do not allow research or scoring to crowd out concrete gameplay ideas.
- Do not show a table when the user asked for ideas.
- Do not turn a new map, palette, title, or damage table into a separate-game recommendation.
- Do not create code, art, release media, deployment, or publication work during Stage A.
- Preserve user files and unrelated work.

## Automation resources

- `scripts/scaffold_ideation.py`: create portfolio and formal decision artifacts without overwriting existing records.
- `scripts/validate_ideation.py`: validate saved decisions, finalist contracts, estimates, research provenance, rankings, and prototype handoffs.
