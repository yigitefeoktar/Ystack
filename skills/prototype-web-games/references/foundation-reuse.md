# Foundation Selection and Reuse

Reuse the narrowest mature foundation that already solves expensive systems required by the prompt. Do not force unrelated mechanics into the wrong base.

## Selection order

1. Existing game with the same interaction model.
2. User's genre foundation with compatible controls, camera, simulation, and content model.
3. Related project whose surrounding systems save more work than adaptation costs.
4. A small project from scratch when reuse would create more coupling than value.

Inspect the source and run it before choosing. Do not select a base from its title or README alone.

## Reuse map

Record:

- `keep`: systems used without game-specific changes;
- `change`: shared behavior requiring a small deliberate modification;
- `disable`: old game rules that must not leak into the new experience; and
- `add`: rules or content unique to the prototype.

Example for a matching-enemy shooter:

```text
keep: movement, aiming, shooting, collisions, enemy framework, camera, touch controls
change: spawning and HUD progress
disable: permanent ricochet accumulation and its scoring
add: color/type match tracking, level-up rule, match feedback
```

## Version and ownership

- Record the exact repository or local location and commit/revision.
- Preserve the foundation's license and asset rights.
- Do not silently push prototype-specific behavior into a shared remote foundation.
- Fix a genuinely shared bug in the foundation only when that change is in scope and verified against existing consumers.
- Keep successful older games pinned to known foundation versions until deliberately upgraded.

## Monolith handling

Do not pause the prototype for a complete engine rewrite. Create only the seams needed by this experiment:

- isolate the new rule state;
- route input through named actions;
- expose configuration rather than scattered constants;
- keep new rendering/effects separate from new rules; and
- add pure tests around extracted rule functions.

If the only implementation path is another large all-in-one file, stop and create a minimal module boundary before adding substantial new behavior.

## Multiplayer rule

Use existing stable networking when the foundation already provides it and human interaction is central. Otherwise use bots or local simulation for the first prototype. Do not build accounts, matchmaking, production servers, anti-cheat, and reconnect infrastructure merely to test a mechanic that bots can expose.

For a multiplayer prototype, keep authoritative outcomes outside untrusted clients and test with at least two clients.

## Distinct experience

Reuse code aggressively but preserve a distinct player experience. The prototype must change decisions, objective, progression, match development, or another central rule—not only colors, map art, title, or damage values.
