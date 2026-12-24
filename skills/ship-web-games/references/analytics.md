# ByteBrew and Reconstructable Gameplay Telemetry

ByteBrew analytics and the reconstructable action log are required publication systems. Share stable `session_id` and `replay_id` values between them, but keep their storage responsibilities separate.

Last verified: 2026-07-17

## Adapter boundary

Keep gameplay independent of provider calls. Expose a small analytics adapter and a replay recorder. Platform-specific code may initialize ByteBrew, CrazyGames lifecycle events, replay storage, or local QA storage.

Do not assume ByteBrew provides video or DOM session replay. Its JavaScript SDK supports web-game sessions, custom events, remote configuration, and analytics. The game must implement its own action-log recorder and reconstruction path.

## ByteBrew dashboard workflow

1. Open the ByteBrew dashboard in authenticated Chrome.
2. Ask the user to sign in or complete two-factor authentication in the visible browser when required.
3. Confirm the intended studio/account and approved game name before creating an app.
4. Select the current Add New App flow and enter the approved name, platform, genre, subgenre, description, and icon when requested. Inspect the live form because fields can change.
5. Open the new app's Settings page and locate the web App/Game ID and SDK Key.
6. Configure the project through named environment/configuration fields. Do not put key values in the release manifest, logs, screenshots, or chat.
7. Install the current JavaScript SDK and initialize it with the game version.
8. Trigger a local or preview QA session.
9. Open ByteBrew's Events Manager or real-time analytics and verify the expected events arrive in the correct app.
10. Record only the dashboard app URL/identifier and verification result in release evidence.

ByteBrew documents that browser-delivered identifiers cannot be perfectly concealed. Do not describe a client bundle value as a true server secret, and never expose unrelated account credentials.

Official references:

- https://docs.bytebrew.io/sdk/javascript
- https://docs.bytebrew.io/startup/addgames
- https://docs.bytebrew.io/dashboard/gamesettings
- https://docs.bytebrew.io/dashboard/analytics

## Required event vocabulary

Use ByteBrew-compatible names without spaces, periods, or colons. Track applicable events with stable, low-cardinality parameters:

- `game_loaded`
- `menu_viewed`
- `tutorial_started`
- `tutorial_step`
- `tutorial_completed`
- `tutorial_skipped`
- `run_started`
- `run_ended`
- `level_started`
- `level_completed`
- `level_failed`
- `player_died`
- `progression_milestone`
- `replay_started`
- `replay_completed`
- `replay_diverged`
- `error_recovered`

Include game version, mode, control scheme, orientation, result, duration, and `replay_id` when useful. Do not send names, emails, authentication tokens, free-form chat, or high-cardinality raw action payloads as analytics parameters.

## Action-log record

Record enough information to reproduce gameplay with the normal game simulation:

```text
header
  replay format version
  game/build version
  replay_id and session_id
  map/mode/configuration
  initial random seed or deterministic state
  fixed simulation tick rate
  viewport, orientation, and control scheme

timeline
  tick number
  normalized gameplay action
  compact action payload

checkpoints
  tick number
  deterministic checksum
  occasional correction snapshot when required

result
  final score/state/outcome
```

Normalize actions such as move, aim, shoot, select, drag, pause, or ability use. Do not record raw browser activity outside the game.

## Determinism and corrections

- Drive replay by simulation ticks, not wall-clock timestamps alone.
- Record or seed every random source affecting gameplay.
- Assign stable entity IDs when later actions reference objects.
- Add periodic checksums to detect divergence.
- For physics or browser-sensitive simulations, store occasional correction snapshots or authoritative state deltas instead of pretending inputs alone are deterministic.
- Include the build version and fail clearly when a replay format or game version is incompatible.
- For multiplayer, capture authoritative server messages or corrections required to reconstruct the local view.

## Coverage and storage

The default production policy is to record every gameplay session. Use compact batching and a dedicated replay-storage transport when the action volume is too large for analytics events. Send ByteBrew a session summary and `replay_id`; do not emit a separate analytics event for every movement sample.

Define and record:

- storage provider or endpoint;
- upload batching and retry behavior;
- retention period;
- maximum record size and truncation behavior;
- behavior when the player is offline;
- privacy notice decision; and
- a replay viewer or documented reconstruction entry point.

Do not block gameplay when replay upload fails. Mark incomplete records and report upload health through bounded analytics events.

## Verification gate

Pass only when:

- ByteBrew initializes in the intended environment;
- required events appear in the correct dashboard app;
- one QA action log is stored;
- the replay viewer reconstructs it;
- checkpoint checksums and final result match; and
- privacy/storage choices are recorded and approved where required.
