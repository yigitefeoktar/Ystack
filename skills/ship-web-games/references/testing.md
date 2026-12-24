# Release Testing Contract

Use automation for repeatable behavior and manual play for feel, touch usability, media review, and portal verification. A successful build is not sufficient evidence.

## Required automated or supervised checks

Record each applicable result in `release/qa/qa-report.json`:

- dependencies install from the committed lockfile;
- lint/typecheck or the engine-equivalent static check;
- automated tests;
- production build;
- browser boot without fatal errors;
- main menu and Play action;
- fresh-player tutorial/onboarding completion;
- core loop and defining action;
- end, restart, and return-to-menu behavior;
- desktop controls;
- mobile touch controls;
- responsive layout and declared orientation behavior;
- focus/background recovery;
- console errors and failed required requests;
- ByteBrew initialization and required event arrival;
- action-log recording, reconstruction, and checkpoint match;
- audio/mute when audio exists;
- save/reload when persistence exists; and
- multiplayer synchronization and authority checks when multiplayer exists.

Canvas games may expose a test-only deterministic seed, state inspection hook, or replay fixture. Do not ship privileged debug controls.

## Viewport evidence

Always test:

- desktop `1920x1080`;
- desktop `1366x768`;
- mobile landscape `844x390` when landscape or responsive;
- mobile portrait `390x844` when portrait or responsive.

When CrazyGames is targeted, also test every viewport currently listed in its official requirements. Store passing screenshots for one desktop state and every supported mobile orientation. Store screenshots or traces for failures.

## Manual play

Complete at least:

- one full keyboard/mouse session;
- one full touch session on a real or accurately emulated mobile device;
- one fresh-save tutorial session;
- one recorded session that is reconstructed in the replay viewer; and
- one background/foreground and resize/orientation recovery check.

Record counts rather than claiming a generic amount of testing. Increase coverage for multiplayer, long sessions, procedural generation, physics-heavy games, or releases with expensive remote state.

## Replay proof

For one test session:

1. Record the build version, initial configuration, seed, tick rate, inputs/actions, and checkpoints.
2. Load the record in the replay viewer or replay mode.
3. Reconstruct the session using normal game code.
4. Compare checkpoint checksums and final score/result.
5. Fail the gate when divergence is unexplained.

For multiplayer, include authoritative server messages or state corrections required for reconstruction.

## Human approvals

Record only approvals explicitly provided by the user:

- branding/name/status;
- onboarding;
- PC/mobile experience;
- website listing and production publication;
- CrazyGames images/videos;
- CrazyGames description/tags/controls; and
- final CrazyGames submission.

Media generation is not media approval. Portal preparation is not submission approval.

## Status vocabulary

Use only `passed`, `failed`, `not_run`, or `not_applicable` for checks. Use only `approved`, `pending`, or `not_applicable` for human approvals. Include evidence paths or concise notes; never mark an unrun check passed.
