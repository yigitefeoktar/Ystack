# Release Contract

Store release metadata at `release/game-release.json` and evidence at `release/qa/qa-report.json`. Use schema version 2.

Run the scaffold instead of recreating the structures manually:

`python <skill-dir>/scripts/scaffold_release.py <project-root> --targets website,crazygames`

## Release manifest

The canonical structure is:

```json
{
  "schemaVersion": 2,
  "game": {
    "title": "",
    "slug": "",
    "version": "0.1.0",
    "publicStatus": "prototype",
    "shortDescription": "",
    "longDescription": "",
    "tags": [],
    "orientation": "landscape",
    "supportsDesktop": true,
    "supportsMobile": true,
    "tutorialMode": "contextual"
  },
  "source": {
    "repositoryUrl": "",
    "productionBranch": "main",
    "releaseCommit": ""
  },
  "build": {
    "command": "npm run build",
    "outputDirectory": "dist"
  },
  "capabilities": {
    "multiplayer": false,
    "saving": true,
    "audio": true
  },
  "telemetry": {
    "bytebrew": {
      "required": true,
      "appCreated": false,
      "dashboardAppUrl": "",
      "appIdConfigName": "VITE_BYTEBREW_APP_ID",
      "sdkKeyConfigName": "VITE_BYTEBREW_SDK_KEY",
      "eventsVerified": false
    },
    "replay": {
      "required": true,
      "recordingCoverage": "all",
      "formatVersion": "1",
      "storageProvider": "",
      "replayViewer": "",
      "retentionDays": 30,
      "privacyReviewed": false
    }
  },
  "targets": {
    "website": {},
    "crazygames": {}
  }
}
```

Allowed values:

- `publicStatus`: `prototype`, `beta`, or `live`.
- `orientation`: `landscape`, `portrait`, or `responsive`.
- `tutorialMode`: `contextual`, `interactive`, `guided_first_level`, or `controls_and_practice`.
- `recordingCoverage`: use `all` for the current production policy.

Do not store ByteBrew key values, account tokens, API secrets, or passwords in the manifest. Store configuration variable names and non-secret dashboard identifiers only.

## Website target

When enabled, use:

```json
{
  "enabled": true,
  "state": "not_started",
  "vercelProject": "",
  "productionUrl": "",
  "deployedCommit": "",
  "catalogRepositoryUrl": "",
  "catalogEntryId": ""
}
```

Allowed `state` values are `not_started`, `ready`, and `published`. Website publication is complete only at `published` with the exact deployed commit and verified production URL.

## CrazyGames target

When enabled, use:

```json
{
  "enabled": true,
  "state": "not_started",
  "phase": "basic",
  "sdkVersion": "3",
  "developerPortalGameId": "",
  "mobileHomepageTarget": true
}
```

Allowed `state` values are `not_started`, `draft`, `ready_for_review`, `submitted`, and `live`. A prepared listing may stop at `ready_for_review`; `submitted` requires explicit final-submission approval.

## QA evidence

The scaffold creates:

- tested commit;
- manual desktop, mobile, tutorial, and replay-session counts;
- required viewport statuses;
- named core and conditional check statuses;
- human approval statuses;
- notes and artifact paths.

Use only `passed`, `failed`, `not_run`, and `not_applicable` for checks. Use only `approved`, `pending`, and `not_applicable` for approvals.

Do not lower a gate to make an incomplete release pass. Mark a check `not_applicable` only when the related capability or target is truly absent.
