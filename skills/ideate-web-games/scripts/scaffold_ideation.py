#!/usr/bin/env python3
"""Create non-destructive portfolio and idea-decision artifacts."""

from __future__ import annotations

import argparse
import json
from datetime import datetime, timezone
from pathlib import Path


OBJECTIVE = "maximize_expected_long_term_portfolio_profit_per_development_week"
MODES = {
    "next-game",
    "foundation-ideas",
    "portfolio-gap",
    "improve-idea",
    "compare",
    "wildcard",
    "evaluate-game",
    "learn",
    "audit",
}


def write_if_missing(path: Path, payload: dict) -> bool:
    if path.exists():
        return False
    path.write_text(json.dumps(payload, indent=2) + "\n", encoding="utf-8")
    return True


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("project_root", type=Path)
    parser.add_argument("--mode", choices=sorted(MODES), default="next-game")
    args = parser.parse_args()

    root = args.project_root.resolve()
    ideation = root / "ideation"
    ideation.mkdir(parents=True, exist_ok=True)

    portfolio = {
        "schema_version": 1,
        "objective": OBJECTIVE,
        "target_platforms": ["crazygames", "website"],
        "constraints": {
            "pc_required": True,
            "mobile_required": True,
            "preferred_prototype_days": None,
            "preferred_release_days": None,
            "content_budget": "unknown",
            "maintenance_tolerance": "unknown",
            "multiplayer_tolerance": "unknown",
        },
        "foundations": [],
        "released_games": [],
        "rejected_or_merged_ideas": [],
        "portfolio_lessons": [],
    }

    decision = {
        "schema_version": 1,
        "status": "draft",
        "mode": args.mode,
        "objective": OBJECTIVE,
        "created_at": datetime.now(timezone.utc).isoformat(),
        "platform_research": {
            "status": "not_needed" if args.mode == "audit" else "blocked",
            "checked_at": None,
            "official_sources": [],
            "catalogue_observations": [],
            "inferences": [],
            "blocked_reason": "Not researched yet" if args.mode != "audit" else None,
        },
        "portfolio_snapshot": {
            "source": "ideation/game-portfolio.json",
            "known_foundations": [],
            "comparable_games": [],
            "evidence_summary": "",
        },
        "assumptions": [],
        "candidates": [],
        "ranking": {
            "best_expected_return": None,
            "fastest_useful_experiment": None,
            "highest_upside": None,
            "best_foundation_investment": None,
            "primary_recommendation": None,
            "fallback_recommendation": None,
            "rationale": "",
        },
        "selection": {
            "status": "awaiting_user",
            "selected_candidate_id": None,
            "user_direction": None,
        },
        "prototype_handoff": {
            "selected_candidate_id": None,
            "immutable_hook": None,
            "prototype_question": None,
            "core_rules": [],
            "foundation": None,
            "reuse_map": {"keep": [], "change": [], "disable": [], "add": []},
            "representative_environment": None,
            "minimum_content": [],
            "pc_control_intent": None,
            "mobile_control_intent": None,
            "success_observations": [],
            "revise_or_kill_observations": [],
            "explicit_exclusions": [],
            "unresolved_non_core_choices": [],
        },
    }

    created = []
    for path, payload in (
        (ideation / "game-portfolio.json", portfolio),
        (ideation / "idea-decision.json", decision),
    ):
        if write_if_missing(path, payload):
            created.append(str(path))

    if created:
        print("Created:")
        for path in created:
            print(f"- {path}")
    else:
        print("No files created; ideation artifacts already exist.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
