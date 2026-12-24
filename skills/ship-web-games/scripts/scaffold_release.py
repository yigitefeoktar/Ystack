#!/usr/bin/env python3
"""Create a schema-v2 release contract for a playable web-game prototype."""

from __future__ import annotations

import argparse
import json
from pathlib import Path


CORE_CHECKS = (
    "dependencies",
    "typecheck_lint",
    "automated_tests",
    "production_build",
    "browser_boot",
    "main_menu",
    "start_game",
    "tutorial_fresh_player",
    "core_loop",
    "end_restart_menu",
    "desktop_controls",
    "mobile_touch_controls",
    "responsive_layout",
    "orientation_behavior",
    "focus_background_recovery",
    "console_errors",
    "asset_requests",
    "bytebrew_initialization",
    "bytebrew_required_events",
    "replay_recording",
    "replay_reconstruction",
    "replay_checkpoint_match",
)


def parse_targets(value: str) -> set[str]:
    targets = {item.strip().lower() for item in value.split(",") if item.strip()}
    invalid = targets - {"website", "crazygames"}
    if invalid:
        raise argparse.ArgumentTypeError(f"unknown targets: {', '.join(sorted(invalid))}")
    if not targets:
        raise argparse.ArgumentTypeError("select website, crazygames, or both")
    return targets


def write_json(path: Path, data: dict, force: bool) -> bool:
    if path.exists() and not force:
        return False
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
    return True


def write_text(path: Path, value: str, force: bool) -> bool:
    if path.exists() and not force:
        return False
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(value, encoding="utf-8")
    return True


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("project_root", type=Path)
    parser.add_argument(
        "--targets",
        type=parse_targets,
        default={"website", "crazygames"},
        help="comma-separated: website,crazygames",
    )
    parser.add_argument("--force", action="store_true")
    args = parser.parse_args()

    root = args.project_root.resolve()
    release = root / "release"
    website_enabled = "website" in args.targets
    crazygames_enabled = "crazygames" in args.targets

    manifest = {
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
            "supportsDesktop": True,
            "supportsMobile": True,
            "tutorialMode": "contextual",
        },
        "source": {
            "repositoryUrl": "",
            "productionBranch": "main",
            "releaseCommit": "",
        },
        "build": {
            "command": "npm run build",
            "outputDirectory": "dist",
        },
        "capabilities": {
            "multiplayer": False,
            "saving": True,
            "audio": True,
        },
        "telemetry": {
            "bytebrew": {
                "required": True,
                "appCreated": False,
                "dashboardAppUrl": "",
                "appIdConfigName": "VITE_BYTEBREW_APP_ID",
                "sdkKeyConfigName": "VITE_BYTEBREW_SDK_KEY",
                "eventsVerified": False,
            },
            "replay": {
                "required": True,
                "recordingCoverage": "all",
                "formatVersion": "1",
                "storageProvider": "",
                "replayViewer": "",
                "retentionDays": 30,
                "privacyReviewed": False,
            },
        },
        "targets": {
            "website": {
                "enabled": website_enabled,
                "state": "not_started",
                "vercelProject": "",
                "productionUrl": "",
                "deployedCommit": "",
                "catalogRepositoryUrl": "",
                "catalogEntryId": "",
            },
            "crazygames": {
                "enabled": crazygames_enabled,
                "state": "not_started",
                "phase": "basic",
                "sdkVersion": "3",
                "developerPortalGameId": "",
                "mobileHomepageTarget": True,
            },
        },
    }

    qa = {
        "schemaVersion": 2,
        "testedCommit": "",
        "manualSessions": {
            "desktop": 0,
            "mobile": 0,
            "freshTutorial": 0,
            "replayReconstruction": 0,
        },
        "viewports": {
            "1920x1080": "not_run",
            "1366x768": "not_run",
            "844x390": "not_run",
            "390x844": "not_applicable",
            "907x510": "not_run" if crazygames_enabled else "not_applicable",
            "1216x684": "not_run" if crazygames_enabled else "not_applicable",
            "1077x606": "not_run" if crazygames_enabled else "not_applicable",
            "1536x864": "not_run" if crazygames_enabled else "not_applicable",
            "1280x720": "not_run" if crazygames_enabled else "not_applicable",
            "800x450": "not_run" if crazygames_enabled else "not_applicable",
            "1080x607": "not_run" if crazygames_enabled else "not_applicable",
        },
        "checks": {name: "not_run" for name in CORE_CHECKS},
        "conditionalChecks": {
            "audio_mute": "not_run",
            "save_reload": "not_run",
            "multiplayer_two_client": "not_applicable",
            "multiplayer_disconnect": "not_applicable",
            "multiplayer_authority": "not_applicable",
            "website_catalog_entry": "not_run" if website_enabled else "not_applicable",
            "website_production_smoke": "not_run" if website_enabled else "not_applicable",
            "website_deployed_commit": "not_run" if website_enabled else "not_applicable",
            "crazygames_preview_desktop": "not_run" if crazygames_enabled else "not_applicable",
            "crazygames_preview_mobile": "not_run" if crazygames_enabled else "not_applicable",
            "crazygames_sdk": "not_run" if crazygames_enabled else "not_applicable",
            "crazygames_gameplay_events": "not_run" if crazygames_enabled else "not_applicable",
            "crazygames_save": "not_run" if crazygames_enabled else "not_applicable",
            "crazygames_ad_fallback": "not_run" if crazygames_enabled else "not_applicable",
        },
        "approvals": {
            "branding": "pending",
            "onboarding": "pending",
            "desktop_mobile": "pending",
            "website_listing": "pending" if website_enabled else "not_applicable",
            "website_publication": "pending" if website_enabled else "not_applicable",
            "crazygames_media": "pending" if crazygames_enabled else "not_applicable",
            "crazygames_listing": "pending" if crazygames_enabled else "not_applicable",
            "crazygames_submission": "pending" if crazygames_enabled else "not_applicable",
        },
        "notes": [],
        "artifacts": [],
    }

    created: list[str] = []
    if write_json(release / "game-release.json", manifest, args.force):
        created.append("release/game-release.json")
    if write_json(release / "qa" / "qa-report.json", qa, args.force):
        created.append("release/qa/qa-report.json")
    if write_text(release / "replay" / ".gitkeep", "", args.force):
        created.append("release/replay/.gitkeep")

    if website_enabled:
        if write_text(release / "website" / "screenshots" / ".gitkeep", "", args.force):
            created.append("release/website/screenshots/.gitkeep")

    if crazygames_enabled:
        listing = {
            "name": "",
            "shortDescription": "",
            "longDescription": "",
            "tags": [],
            "supportedDevices": ["desktop", "mobile"],
            "orientation": "landscape",
        }
        placeholders = {
            "crazygames/description.md": "# Description\n\n",
            "crazygames/controls.md": "# Controls\n\n",
            "crazygames/covers/.gitkeep": "",
            "crazygames/videos/.gitkeep": "",
        }
        if write_json(release / "crazygames" / "listing.json", listing, args.force):
            created.append("release/crazygames/listing.json")
        for relative, value in placeholders.items():
            if write_text(release / relative, value, args.force):
                created.append(f"release/{relative}")

    if created:
        print("Created:")
        for item in created:
            print(f"  {item}")
    else:
        print("No files changed. Use --force to overwrite scaffolded files.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
