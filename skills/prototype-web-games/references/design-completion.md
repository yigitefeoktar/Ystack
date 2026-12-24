# Design Completion

Turn an incomplete prompt into a coherent prototype before coding. Keep the user's defining idea invariant; supply the missing rules required to make it playable.

## Extract the invariant

Identify:

- the unusual mechanic or fantasy the user explicitly requested;
- the genre expectations implied by the prompt;
- what would make the result no longer feel like the requested game; and
- the single uncertainty the prototype should test.

Do not replace the requested hook with a more conventional game merely because it is easier.

## Complete the design

Define:

- player verbs and controls;
- game objects and state;
- objective, failure/session-end condition, and victory/milestone;
- core loop;
- real-time, turn-based, or hybrid timing;
- exact event/update resolution order;
- interactions, restrictions, formulas, and simultaneous-event rules;
- session progression and difficulty;
- minimum content;
- tunable balance parameters;
- critical edge cases; and
- explicit exclusions.

Use concrete defaults. Avoid phrases such as “appropriate damage,” “some enemies,” or “balanced difficulty.” Put initial values in configuration so they can be changed after playtesting.

## Resolve ambiguity without a long interview

1. List plausible interpretations internally.
2. Prefer the version that is easiest to understand, produces repeated decisions, preserves the user's hook, and can be tested with a small complete loop.
3. Record the chosen interpretation and assumptions.
4. Continue after announcing important assumptions.
5. Ask the user only when no reasonable default exists and the choice changes the fundamental mathematical rule, player ownership, multiplayer model, or identity of the game.

All implementation-blocking questions must be resolved or deliberately represented as tunable configuration. Keep `concept.unresolvedQuestions` empty before implementation begins.

## Simulate before coding

Run three short paper simulations:

- **New player:** describe the first minute and first meaningful outcome.
- **Competent player:** identify the decisions and strategies that emerge.
- **Exploitative player:** identify a dominant, degenerate, unwinnable, or confusing strategy.

Change the rules when a simulation exposes an obvious failure. Record the resulting assumption or balance parameter.

## Mathematical and generated games

- Define terminology with examples.
- Prove generated challenges have at least one valid solution.
- Separate generation, validation, scoring, and presentation.
- Add pure tests for known examples, boundaries, impossible states, and generated solvability.
- Prevent trivial repetitions from dominating unless repetition is the intended strategy.

For an ambiguous prime-power prompt, explicitly state whether tiles are prime powers, whether terms may repeat, how targets are produced, and how solvability is guaranteed.

## Turn-based and hybrid games

- Define action order and when a turn ends.
- Define line of sight, obstruction, range, targeting, damage, capture, death, and simultaneous resolution.
- Define tie and double-elimination behavior.
- State which legacy genre rules remain and which are replaced.

For an HP-and-bullets chess prompt, resolve when pieces fire, which pieces are targets, whether bullets resolve immediately, whether normal capture remains, and whether victory is checkmate, capture, king HP, or a combination.

## Coherence gate

Before coding, confirm:

- every player action changes or investigates meaningful state;
- every important state change has a rule and later a feedback plan;
- the objective and ending follow from the mechanics;
- the resolution order has no undefined collisions or simultaneous outcomes;
- the minimum content can test the hypothesis; and
- excluded features do not block the core loop.
