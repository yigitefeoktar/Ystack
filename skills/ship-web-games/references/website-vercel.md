# Website, GitHub, and Vercel Publication

Last verified: 2026-07-16

## Required public identity

Use the approved values from `release/game-release.json`:

- game name;
- slug;
- public status: `prototype`, `beta`, or `live`;
- short and long descriptions;
- tags;
- supported devices and orientation; and
- version.

Do not silently invent or change public branding. Record the user's approval in the QA report.

## Required website assets

Place:

- `release/website/app-icon-512.png` at `512x512`;
- `release/website/app-icon-192.png` at `192x192`;
- `release/website/social-card-1200x630.png` at `1200x630`;
- `release/website/screenshots/desktop.png`; and
- `release/website/screenshots/mobile.png`.

Configure the game page's favicon, title, description, Open Graph metadata, canonical URL, and theme color. Keep the icon readable at small size. Use original or properly licensed assets.

## GitHub gate

- Use a dedicated repository or an explicitly approved monorepo directory.
- Record the repository URL, production branch, and release commit.
- Commit source, lockfile, build configuration, and required public assets.
- Exclude credentials, access tokens, local replay records containing player data, raw temporary captures, and oversized source media.
- Push only intentional changes after inspecting the dirty worktree and remote target.

## Authenticated workflow

Use the user's authenticated Chrome session when repository or Vercel setup requires the dashboard. Ask the user to sign in or complete two-factor authentication in the visible browser, then resume. Confirm the target GitHub owner, repository visibility, Vercel account, and project name before creation.

## Vercel gate

- Connect the approved GitHub repository to a Vercel project.
- Configure framework, root directory, build command, output directory, and environment variables.
- Use a preview deployment for release validation when available.
- Publish the exact tested commit to production.
- Verify HTTPS, direct navigation, refresh, assets, mobile/desktop controls, console, ByteBrew initialization, and replay upload behavior.
- Record the Vercel project, production URL, and deployed commit.

Do not treat client-prefixed environment variables as secrets. Keep true server credentials out of browser bundles.

Official references:

- https://vercel.com/docs/git
- https://vercel.com/docs/git/vercel-for-github

## Website catalogue

Inspect the user's website repository and existing game-entry schema before editing. Add or update one entry containing at least:

- title;
- slug;
- production URL;
- icon;
- short description;
- tags;
- supported devices;
- orientation; and
- `prototype`, `beta`, or `live` status.

Do not invent a catalogue schema. Use the current site component/data structure and preserve unrelated changes.

## User review and completion

Before production publication:

1. Show the user the name, icon, public status, description, tags, and destination URL.
2. Obtain website-listing approval.
3. Obtain production-publication approval.
4. Deploy and update the website.
5. Open the live game and verify one desktop and one mobile play path.

Set `targets.website.state` to `published` only after the live URL and deployed commit are verified.
