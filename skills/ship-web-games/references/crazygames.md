# CrazyGames Preparation and Submission

Last verified: 2026-07-16

Re-check official requirements and inspect the current Developer Portal before submission. Treat the portal as the source of truth when its current fields differ from this reference.

## Build and SDK gate

For Basic Launch:

- SDK integration is currently optional and ads are disabled.
- If the SDK is present, emit gameplay lifecycle events correctly.
- Keep ads-disabled and unavailable paths playable.

For Full Launch:

- Integrate the current CrazyGames SDK; current HTML5 documentation uses SDK v3.
- Initialize before use and handle the SDK-disabled website environment.
- Emit gameplay start/stop at real gameplay boundaries.
- Use the Data module when saving progression on CrazyGames.
- Respect platform mute settings.
- Use only CrazyGames ads and only at valid gameplay breaks.
- Implement applicable multiplayer room and invite integration.

Keep CrazyGames calls behind a platform adapter so the same game works on the user's Vercel website.

## Current technical gate

- Total bundle: maximum `250MB`.
- File count: maximum `1500`.
- Initial download: maximum `50MB`.
- Initial download for mobile-homepage eligibility: maximum `20MB`.
- Externally loaded games: reach gameplay within the currently allowed time.
- Use relative bundle paths.
- Support current required browsers and Chromebook-class hardware.
- Support keyboard/mouse and touch because this production policy targets PC and mobile.
- Keep physics stable across refresh rates.
- Do not add a custom fullscreen button when the platform provides one.

Test every viewport currently listed at:

- https://docs.crazygames.com/requirements/technical/

## Gameplay and policy gate

- Reach gameplay using the current allowed launch flow.
- Provide English text.
- Teach controls and objective visually through a skippable first-player flow.
- Keep UI readable at device-pixel ratio 1.
- Avoid browser-conflicting controls.
- Remove prohibited cross-promotion and external calls to action.
- Keep content appropriate for the current audience requirement.
- Use original or properly licensed names, visuals, audio, and other content.
- Add a privacy/terms notice when the game collects additional personal data requiring one.

## Submission package

Place:

- `release/crazygames/app-icon-512.png`;
- `release/crazygames/covers/landscape-1920x1080.png`;
- `release/crazygames/covers/portrait-800x1200.png`;
- `release/crazygames/covers/square-800x800.png`;
- `release/crazygames/videos/landscape-1920x1080.mp4`;
- `release/crazygames/videos/portrait-1080x1620.mp4`;
- `release/crazygames/description.md`;
- `release/crazygames/controls.md`; and
- `release/crazygames/listing.json` containing the approved name, tags, supported devices, orientation, public description, and other repeated portal fields.

The portal may not request a separate icon; keep one in the package as the canonical approved identity asset and use it wherever the current form asks for an icon.

## Cover and video policy

Use actual representative gameplay for screenshots and videos. Generated artwork may be used for original covers or the icon, but never to fabricate gameplay evidence.

Current cover sizes:

- landscape `1920x1080`;
- portrait `800x1200`;
- square `800x800`.

Current video policy:

- `15-20` seconds;
- maximum `50MB`;
- landscape 1080p, 16:9;
- portrait 1080p, 2:3;
- no sound, black bars, cursor, opening transition, fast-forwarding, social icons, or promotional text; and
- show clear, exciting, honest gameplay immediately.

Re-check:

- https://docs.crazygames.com/requirements/game-covers/
- https://docs.crazygames.com/requirements/quality/

## Developer Portal workflow

1. Open the Developer Portal in authenticated Chrome.
2. Ask the user to sign in or complete two-factor authentication in the visible browser when required.
3. Confirm the target developer account and approved game name.
4. Create a draft or open the existing game entry.
5. Inspect the current form and fill fields from the release manifest and listing files. Do not guess tags, declarations, save behavior, ownership, or privacy answers.
6. Upload the tested build and approved assets.
7. Use the current Preview/QA tool and complete PC and mobile checks.
8. Present the final name, description, tags, controls, icon/covers, videos, and portal warnings to the user.
9. Ask the user to review every video and image and explicitly approve the listing.
10. Set state to `ready_for_review` and stop unless final submission was explicitly requested.
11. When the user explicitly approves submission, click the current final submission control and verify the resulting portal state.

When user interaction is required, identify the portal and visible control label and ask for one action at a time. Do not provide stale button-position instructions.

## Completion states

- `draft`: portal entry exists but preparation is incomplete.
- `ready_for_review`: build, media, listing, Preview QA, and media/listing approvals pass; final submission remains pending.
- `submitted`: the user approved the exact final submission and the portal confirms receipt.
- `live`: the published listing and game have been verified.

Official sources:

- https://docs.crazygames.com/
- https://docs.crazygames.com/requirements/technical/
- https://docs.crazygames.com/requirements/gameplay/
- https://docs.crazygames.com/requirements/ads/
- https://docs.crazygames.com/requirements/multiplayer/
- https://docs.crazygames.com/sdk/intro/
- https://docs.crazygames.com/sdk/game/
- https://docs.crazygames.com/sdk/data/
