---
name: ship-web-games
description: Turn an existing playable browser-game prototype into a tested, observable, published product. Use when Codex must harden a web game for desktop and mobile, add first-player onboarding, integrate ByteBrew and reconstructable action-log replays, prepare release metadata and media, connect GitHub and Vercel, add the game to the user's website, operate authenticated release dashboards with the user, or prepare and submit a CrazyGames release. Do not use this skill to invent a new game prototype from nothing.
---

# Ship Web Games

## Scope

Accept a playable prototype as input. Convert it into a release candidate, publish it on the user's website, and prepare or submit it to CrazyGames. Treat prototype creation and game-concept design as separate work.

Do not call the game done merely because it builds. Report the exact achieved state: `release candidate`, `website published`, `CrazyGames ready for review`, `CrazyGames submitted`, or `CrazyGames live`.

## Select the operating mode

- `audit`: inspect the prototype and report missing release gates; make no changes unless asked.
- `harden`: implement desktop/mobile support, onboarding, telemetry, reconstructable replay, tests, and release evidence; do not publish.
- `publish-website`: complete GitHub, Vercel, and website-catalogue publication.
- `prepare-crazygames`: complete the CrazyGames build, listing, media, Preview QA, and user review; stop before final submission.
- `submit-crazygames`: submit only after the user explicitly approves the final listing and submission.
- `publish-all`: perform all applicable stages when the user explicitly requests them.

## Read the required references

Always read:

- [core-definition-of-done.md](references/core-definition-of-done.md) for prototype-to-release hardening.
- [testing.md](references/testing.md) for required release evidence.
- [analytics.md](references/analytics.md) for ByteBrew and reconstructable action-log replay.
- [release-contract.md](references/release-contract.md) for the manifest and QA schemas.

Read conditionally:

- [website-vercel.md](references/website-vercel.md) for GitHub, Vercel, website catalogue, icons, metadata, and production URLs.
- [crazygames.md](references/crazygames.md) for CrazyGames SDK, build, media, Developer Portal, review, or submission work.

Treat external platform rules as time-sensitive. Re-check official documentation before publication when a portal differs from a reference or the reference is more than 30 days old.

## Workflow

1. Inspect repository instructions, source structure, controls, game states, supported viewports, package scripts, deployment configuration, and dirty worktree.
2. Confirm the prototype is actually playable. If its core loop cannot be completed, report that product-development blocker before starting publication work.
3. Locate `release/game-release.json`. If absent, run:

   `python <skill-dir>/scripts/scaffold_release.py <project-root> --targets website,crazygames`

   Select only the targets in scope.
4. Complete the release manifest without guessing names, public status, repository ownership, URLs, analytics application IDs, storage providers, privacy decisions, or portal identifiers.
5. Implement the release-hardening contract: PC and mobile controls, responsive layout, declared orientation behavior, main menu, first-player teaching, end/restart flow, focus recovery, and applicable sound/save behavior.
6. Integrate ByteBrew and reconstructable action-log replay. Use one `session_id` and `replay_id` across analytics and replay records. Prove a recorded QA session reconstructs to matching checkpoints.
7. Run automated browser checks and manual desktop/mobile play. Record real evidence in `release/qa/qa-report.json`; never mark an unrun check as passed.
8. Run the core validator and fix errors:

   `python <skill-dir>/scripts/validate_release.py <project-root> --target core --strict`
9. For website publication, create approved branding assets and catalogue metadata, push the approved source to GitHub, deploy the tested commit through Vercel, update the user's website, verify the live game, and run the website validator.
10. For CrazyGames, integrate the appropriate platform adapter, create real-gameplay media, prepare listing metadata, test in the current Preview tool, obtain the required user approvals, and run the CrazyGames validator.
11. Stop before an irreversible or externally visible final action unless the user has authorized that exact action. A general request to prepare a release is not authorization to submit it.
12. After publication, verify the live build, deployed revision, controls, analytics arrival, and platform listing. Record the resulting URLs and state.

## Authenticated dashboard protocol

Use authenticated Chrome control when available for ByteBrew, GitHub, Vercel, the user's website administration, and CrazyGames.

1. Open the required sign-in page in the visible browser.
2. Ask the user to take over for password entry, passkeys, CAPTCHA, or two-factor authentication. Never request or handle their password in chat.
3. Wait for the user to confirm sign-in, then inspect the current page before acting.
4. Use the portal's current labels and controls; do not rely on hardcoded button positions.
5. When the user must act, give one precise instruction containing the portal, visible control label, and reason. Resume after confirmation.
6. Before creating a public listing or changing remote state, restate the game name and target account/project.
7. Before final CrazyGames submission, show the user the listing, images, and videos and request explicit approval.

## Integrity and authority rules

- Do not fabricate tests, analytics events, replay success, media review, deployment, or portal evidence.
- Do not replace gameplay screenshots or videos with generated fake gameplay. Image generation may create original icon or cover artwork.
- Do not expose credentials, access tokens, or server secrets. Treat client-side SDK identifiers according to the provider's documented web model; never claim a browser-injected value is secret.
- Keep ByteBrew, CrazyGames, storage, and website integrations behind adapters so the game continues to run when a platform SDK is unavailable.
- Capture gameplay actions only. Do not record passwords, free-form text, browser activity outside the game, or unnecessary personal data.
- Preserve user work and unrelated repository changes.
- Ask for direction when branding, privacy, repository ownership, domain, public status, media selection, or listing metadata remains a material user choice.

## Automation resources

- `scripts/scaffold_release.py`: create the schema-v2 release manifest, QA evidence file, and target media directories.
- `scripts/validate_release.py`: validate hardening, ByteBrew/replay evidence, approvals, build artifacts, website assets, deployment fields, and CrazyGames media.
