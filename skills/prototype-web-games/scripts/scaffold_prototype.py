#!/usr/bin/env python3
"""Create a structured game-prototype contract and playtest report."""

from __future__ import annotations

import argparse
import json
from pathlib import Path


CHECKS = (
    "design_complete",
    "rules_coherent",
    "scope_bounded",
    "foundation_verified",
    "rules_tests",
    "production_build",
    "browser_boot",
    "desktop_controls",
    "mobile_controls",
    "core_loop_complete",
    "outcome_restart",
    "objective_progress_clarity",
    "first_minute_clarity",
    "responsive_layout",
    "focus_resize_recovery",
    "no_fatal_errors",
    "visual_identity",
    "primary_action_feedback",
    "success_failure_feedback",
    "audio_feedback",
    "signature_effect",
    "mobile_performance",
    "post_polish_retest",
)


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
    parser.add_argument("--force", action="store_true")
    args = parser.parse_args()

    root = args.project_root.resolve()
    prototype = root / "prototype"

    contract = {
        "schemaVersion": 1,
        "concept": {
            "originalPrompt": "",
            "workingTitle": "",
            "interpretation": "",
            "hook": "",
            "testQuestion": "",
            "designPillars": [],
            "assumptions": [],
            "unresolvedQuestions": [],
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
                "add": [],
            },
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
            "excludedFeatures": [],
        },
        "platform": {
            "supportsDesktop": True,
            "supportsMobile": True,
            "orientation": "landscape",
            "desktopControls": [],
            "mobileControls": [],
        },
        "presentation": {
            "visualStyle": "",
            "palette": [],
            "typography": "",
            "audioMood": "",
            "signatureEffect": "",
            "feedbackEvents": [],
        },
        "architecture": {
            "normalizedInputActions": True,
            "rulesSeparatedFromRendering": True,
            "gameSpecificRulesIsolated": True,
        },
        "build": {
            "command": "npm run build",
            "outputDirectory": "dist",
        },
    }

    report = {
        "schemaVersion": 1,
        "testedSource": "",
        "sessions": {
            "functional": {"desktop": 0, "mobile": 0, "completedLoops": 0},
            "postPolish": {"desktop": 0, "mobile": 0, "completedLoops": 0},
        },
        "viewports": {
            "1920x1080": "not_run",
            "1366x768": "not_run",
            "844x390": "not_run",
            "390x844": "not_applicable",
        },
        "checks": {name: "not_run" for name in CHECKS},
        "playtestNotes": [],
        "decision": "awaiting_user",
        "artifacts": [],
    }

    created: list[str] = []
    if write_json(prototype / "game-prototype.json", contract, args.force):
        created.append("prototype/game-prototype.json")
    if write_json(prototype / "playtest-report.json", report, args.force):
        created.append("prototype/playtest-report.json")
    if write_text(prototype / "artifacts" / ".gitkeep", "", args.force):
        created.append("prototype/artifacts/.gitkeep")

    if created:
        print("Created:")
        for item in created:
            print(f"  {item}")
    else:
        print("No files changed. Use --force to overwrite scaffolded files.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
