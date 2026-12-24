# Polished Prototype Definition

The default output is a polished playable prototype, not a release candidate and not a bare mechanic spike.

## Required loop

- Enter gameplay with minimal friction.
- Perform the defining action.
- Understand current objective and progress.
- Reach a failure, victory, session-end, or meaningful milestone.
- Restart without reloading the development environment.
- Play several repetitions with enough variation to evaluate the mechanic.

Provide a concise controls/objective overlay. A polished main menu, account, campaign, analytics, platform SDK, release listing, and deployment are outside this skill unless essential to the experiment.

## Platform baseline

- Implement functional keyboard/mouse and touch controls.
- Declare `landscape`, `portrait`, or `responsive` orientation.
- Keep critical play and UI visible at `1920x1080`, `1366x768`, and the supported mobile orientation.
- Route controls through normalized gameplay actions so input recording and later replay integration are practical.

## Architecture baseline

- Separate rules/state from rendering and input enough to test pure mechanics.
- Keep game-specific rules isolated from reusable foundation systems when practical.
- Prefer configuration for balance, content lists, effects, and difficulty.
- Avoid speculative abstractions and unrelated refactors.
- Warn when a new source file becomes a large all-in-one implementation; split by responsibility before it becomes the next foundation bottleneck.

## Prototype contract

Store the design at `prototype/game-prototype.json`:

```json
{
  "schemaVersion": 1,
  "concept": {
    "originalPrompt": "",
    "workingTitle": "",
    "interpretation": "",
    "hook": "",
    "testQuestion": "",
    "designPillars": [],
    "assumptions": [],
    "unresolvedQuestions": []
  },
  "foundation": {
    "mode": "scratch",
    "name": "",
    "location": "",
    "revision": "",
    "reuseMap": {
      "keep": [],
      "change": [],
      "disable": [],
      "add": []
    }
  },
  "game": {
    "genre": "",
    "perspective": "",
    "timeModel": "real_time",
    "targetSessionMinutes": 5,
    "playerActions": [],
    "objective": "",
    "failureCondition": "",
    "victoryCondition": "",
    "coreLoop": [],
    "resolutionOrder": [],
    "progression": [],
    "tunableParameters": [],
    "minimumContent": [],
    "excludedFeatures": []
  },
  "platform": {
    "supportsDesktop": true,
    "supportsMobile": true,
    "orientation": "landscape",
    "desktopControls": [],
    "mobileControls": []
  },
  "presentation": {
    "visualStyle": "",
    "palette": [],
    "typography": "",
    "audioMood": "",
    "signatureEffect": "",
    "feedbackEvents": []
  },
  "architecture": {
    "normalizedInputActions": true,
    "rulesSeparatedFromRendering": true,
    "gameSpecificRulesIsolated": true
  },
  "build": {
    "command": "npm run build",
    "outputDirectory": "dist"
  }
}
```

Each `feedbackEvents` item contains `event`, `visual`, and `audio`. Cover at least primary action, success/progress, damage or error, and failure/victory when applicable.

When `foundation.mode` is `existing`, record the exact foundation name, repository or local location, revision, and reuse map. When it is `scratch`, leave foundation identity fields empty rather than inventing them.

## Scope defaults

Prefer:

- one mode;
- one representative map/board/environment;
- the minimum number of enemy, tile, unit, or rule variants needed to expose strategy;
- session progression over permanent progression;
- bots or local play over production multiplayer infrastructure; and
- simple original or generated visuals over time-consuming final assets.

Do not confuse minimum content with no variation. Include enough states to prevent the test from being decided by one repeated trivial action.

## Completion handoff

After validation, leave the prototype decision as `awaiting_user` unless the user has explicitly decided to `continue`, `revise`, `kill`, or `merge`. Approved `continue` prototypes can move to `ship-web-games`.
