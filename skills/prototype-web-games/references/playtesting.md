# Browser Playtesting and Iteration

Play the game twice: once after the functional loop and again after the game-feel pass. Source inspection, build success, and automated DOM checks do not replace interaction.

## Functional playtest

Run the development or production build in a browser and complete:

- one keyboard/mouse session;
- one touch session at the supported mobile orientation;
- one full core loop ending in a result or meaningful milestone;
- one restart; and
- one resize, orientation, focus, or background recovery check relevant to the game.

Inspect console errors and failed required requests. For Canvas games, use test hooks only to inspect state; drive the main test through real inputs.

Evaluate:

- whether the defining mechanic appears quickly;
- whether controls are understandable and responsive;
- whether the objective and progress are visible;
- whether rules produce the intended decisions;
- whether difficulty and pacing have dead time or spikes;
- whether a dominant or degenerate strategy appears; and
- whether the outcome and restart are clear.

Implement fixes before visual polish. Record observation, action, and result; do not merely create a suggestion list.

## Post-polish playtest

Repeat desktop and mobile play after adding visuals, animation, audio, and game juice. Evaluate:

- feedback clarity;
- input responsiveness;
- visual hierarchy;
- effect timing and intensity;
- sound repetition and overlap;
- whether the signature effect supports the mechanic;
- mobile readability and performance;
- restart friction; and
- whether effects obscure targets, numbers, ranges, or hazards.

Implement and retest fixes for weak, noisy, slow, or confusing moments.

## Evidence report

Store evidence at `prototype/playtest-report.json`:

```json
{
  "schemaVersion": 1,
  "testedSource": "",
  "sessions": {
    "functional": {"desktop": 0, "mobile": 0, "completedLoops": 0},
    "postPolish": {"desktop": 0, "mobile": 0, "completedLoops": 0}
  },
  "checks": {},
  "playtestNotes": [],
  "decision": "awaiting_user",
  "artifacts": []
}
```

Each `playtestNotes` item contains:

- `stage`: `functional` or `post_polish`;
- `observation`;
- `action`; and
- `result`.

When verification finds no change is needed, record the behavior verified and say that no change was required. Never invent a defect or fix.

Each artifact contains `type` and `path`. Include existing post-polish `desktop_screenshot` and `mobile_screenshot` artifacts.

Use only `passed`, `failed`, `not_run`, or `not_applicable` for checks. The validator requires applicable functional, PC/mobile, rules, presentation, audio, performance, and post-polish checks to pass.

## User decision

Do not decide that the concept is fun on the user's behalf. Present:

- the test question;
- assumptions;
- what changed after both playtests;
- known limitations; and
- a playable path.

Leave `decision` as `awaiting_user` until the user selects `continue`, `revise`, `kill`, or `merge`.
