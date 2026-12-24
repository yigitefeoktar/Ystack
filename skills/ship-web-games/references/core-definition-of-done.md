# Prototype-to-Release Hardening

Apply these gates after a playable prototype exists. Do not use them to expand the game concept or add speculative modes.

## Prototype acceptance

- Confirm the game boots and its core loop can be played to a meaningful end, failure, or milestone.
- Identify the existing desktop controls, mobile controls, game states, persistence, audio, network dependencies, and platform integrations.
- Stop and report a product-development blocker when the defining mechanic is absent or the core loop cannot be completed.

## Required game states

- Loading or initialization state when startup is not immediate.
- Main menu with the approved game name and one prominent Play action.
- Playable state.
- Pause/resume when compatible with the game.
- Victory, completion, milestone, or game-over state.
- Restart flow and return-to-menu flow.
- Clear error/recovery state for required network or service failures.

For CrazyGames, keep the route from load to gameplay compatible with the current platform requirement. A one-click Play menu is acceptable only when the current rules permit it.

## PC and mobile

Every published game must support both PC and mobile unless the user explicitly changes this policy for a particular release.

- Support keyboard and mouse on PC.
- Support touch controls on mobile without requiring a physical keyboard.
- Declare `landscape`, `portrait`, or `responsive` orientation behavior.
- Keep the HUD, menus, tutorial, and critical play area inside safe bounds.
- Prevent browser scrolling, text selection, context menus, zoom gestures, and browser-conflicting keys from disrupting play where appropriate.
- Use touch targets that can be operated reliably without covering critical gameplay.
- Handle resize, orientation change, device-pixel ratio, focus loss, visibility change, and audio interruption.
- Keep simulation speed and physics stable across common refresh rates.
- Never treat responsive rendering alone as evidence that touch gameplay works.

## First-player teaching

Provide a first-run experience that teaches controls, objective, progress, and failure or victory through play. Choose the smallest suitable form:

- contextual prompts;
- interactive tutorial;
- guided first mission;
- controls panel plus required practice actions; or
- another explicitly documented equivalent.

Allow experienced players to skip or quickly dismiss teaching when that does not break comprehension. Test with fresh save data. Instrument tutorial start, steps, completion, and skip behavior.

## Release usability

- Provide immediate visual and, when applicable, audio feedback for important actions.
- Provide mute controls when the game has audio and respect platform mute settings.
- Save meaningful settings, progress, or records when the game has persistent state.
- Version stored data and recover from missing, malformed, or older values.
- Remove placeholders, dead buttons, debug panels, missing assets, and unexplained errors.
- Avoid secrets and privileged operations in client code.
- Validate untrusted network messages and imported or remote data.

## Release candidate outcome

A release candidate exists only when:

- desktop and mobile play paths pass;
- the first-player teaching flow passes from fresh state;
- ByteBrew events arrive in the intended app;
- an action log can reconstruct a recorded QA session;
- the production build and required tests pass; and
- the user has approved branding, onboarding, and the PC/mobile experience.
