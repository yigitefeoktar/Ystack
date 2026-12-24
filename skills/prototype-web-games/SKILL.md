---
name: prototype-web-games
description: Turn a short or incomplete browser-game idea into a structured, polished, playable first version. Use when Codex must interpret a general game prompt, fill in missing mechanics and edge cases, define the core loop, choose or reuse a genre foundation, implement a web-game prototype with PC and mobile controls, playtest it in a browser, fix gameplay problems, and add coherent visuals, audio, feedback, animation, and game juice. Also use to create mechanically distinct variants from an existing shooter, strategy, puzzle, or other game base. Stop before release packaging, platform dashboards, analytics, Vercel, or CrazyGames publication.
---

# Prototype Web Games

## Target outcome

Produce a polished playable prototype: a narrow but complete game loop that resolves the user's incomplete design, works on PC and mobile, has coherent game feel, and has been played and improved by Codex. Do not stop at a technical mechanic demo.

Use `ship-web-games` only after the user decides the prototype should become a published product.

## Read the required references

Always read:

- [design-completion.md](references/design-completion.md) before implementation.
- [prototype-definition.md](references/prototype-definition.md) for scope, architecture, and the prototype contract.
- [game-feel.md](references/game-feel.md) before the polish pass.
- [playtesting.md](references/playtesting.md) before browser testing and iteration.

Read [foundation-reuse.md](references/foundation-reuse.md) whenever an existing game, repository, genre core, or reusable codebase is available.

## Operating modes

- `build`: default; design and implement a polished first version from a prompt.
- `design`: complete the structured prototype design without implementation.
- `remix`: build a new rule set on an existing foundation while preserving shared systems.
- `revise`: change one important prototype hypothesis and run the build/play/polish loop again.
- `audit`: inspect an existing prototype against this skill without changing it unless asked.

## Workflow

1. Inspect the workspace, repository instructions, available foundations, current source, package scripts, and dirty worktree.
2. Convert the user's prompt into a complete prototype design. Preserve the requested hook, resolve missing rules, define update/turn resolution order and edge cases, and state the single question the prototype will test.
3. Consider alternative interpretations internally. Choose the clearest coherent version with the smallest useful scope. Announce important assumptions and continue unless an ambiguity changes the core mathematical rule, ownership, multiplayer model, or identity of the game.
4. Locate `prototype/game-prototype.json`. If absent, run:

   `python <skill-dir>/scripts/scaffold_prototype.py <project-root>`
5. Complete the contract before coding. Leave no unresolved rule required for implementation. Define explicit excluded features to prevent scope growth.
6. Select the smallest suitable foundation. When reusing one, record its exact identity and create a `keep / change / disable / add` reuse map. Do not refactor unrelated systems before the mechanic is proven.
7. Build the functional loop: start, controls, defining mechanic, objective, outcome, progress feedback, and restart. Route gameplay through normalized input actions. Separate rules/state from rendering and input enough to test the mechanic; do not create another giant all-in-one file.
8. Support functional keyboard/mouse and touch controls. Preserve both when the foundation already provides them. Use the declared orientation and keep essential play/UI visible at desktop and mobile sizes.
9. Test pure rules and generators. Launch the game and play at least one complete desktop session and one complete mobile session. Use real inputs, not only source inspection. Record problems, implement fixes, and retest.
10. Perform a deliberate game-feel pass. Choose a coherent art direction and implement readable hierarchy, animation, audio, critical-action feedback, success/failure feedback, and at least one signature effect supporting the defining mechanic. Do not wait for the user to request individual particles, transitions, sounds, or hover states.
11. Play the polished version again on desktop and mobile. Fix unclear, slow, weak, noisy, or frustrating moments. Do not merely list suggested polish; implement it.
12. Run:

   `python <skill-dir>/scripts/validate_prototype.py <project-root> --strict`
13. Report the tested prototype question, important assumptions, playtest changes, remaining limitations, and current decision: `awaiting_user`, `continue`, `revise`, `kill`, or `merge`.

## Scope discipline

Include only systems needed to evaluate the defining mechanic and make the first version enjoyable. By default exclude campaigns, permanent progression, accounts, advertisements, analytics dashboards, release media, storefront metadata, and deployment work. Include one of these only when it is itself essential to the requested experiment.

Prefer one mode, one representative environment, minimum content variety, and configuration-driven balance. Use bots instead of production networking when bots can test the mechanic; build real networking only when human interaction or networking is the hypothesis.

## Completion and integrity rules

- Never claim a game is fun as an objective fact. Make it coherent and satisfying, then ask the user to judge it.
- Never call the prototype complete because it builds or renders once.
- Never fabricate browser play, mobile input, playtest observations, fixes, screenshots, tests, or polish evidence.
- Never use generated artwork as proof of implemented gameplay. Use original generated art when useful for identity, then verify it in the running game.
- Never hide a weak or undefined loop under visual effects. Fix the functional loop before the polish pass.
- Keep effects readable and performant; game juice must communicate mechanics rather than obscure them.
- Preserve user changes and avoid unrelated foundation rewrites.

## Automation resources

- `scripts/scaffold_prototype.py`: create the structured design and playtest evidence files.
- `scripts/validate_prototype.py`: verify design completeness, scope, architecture, PC/mobile evidence, two-stage playtesting, and game-feel gates.
