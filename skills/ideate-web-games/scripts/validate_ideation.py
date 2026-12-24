#!/usr/bin/env python3
"""Validate ideation artifacts without claiming an idea will be profitable."""

from __future__ import annotations

import argparse
import json
from pathlib import Path
from typing import Any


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
STATUSES = {"draft", "awaiting_user", "selected", "rejected", "superseded"}
GATES = {
    "distinct_experience",
    "clear_hook",
    "decision_depth",
    "pc_mobile_viability",
    "content_feasibility",
    "cheap_testability",
    "platform_viability",
    "operational_viability",
}
SCORES = {
    "development_efficiency",
    "engagement_potential",
    "market_fit",
    "distinctiveness",
    "monetization_fit",
    "foundation_value",
    "mobile_fit",
}
RANKINGS = {
    "best_expected_return",
    "fastest_useful_experiment",
    "highest_upside",
    "best_foundation_investment",
    "primary_recommendation",
    "fallback_recommendation",
}
REQUIRED_CANDIDATE = {
    "id",
    "title",
    "one_sentence_hook",
    "player_fantasy",
    "foundation",
    "defining_mechanic",
    "primary_objective",
    "win_condition",
    "failure_condition",
    "core_loop",
    "player_decisions",
    "intended_tradeoff",
    "session_progression",
    "return_hook",
    "pc_controls",
    "mobile_controls",
    "distinctiveness",
    "prototype_scope",
    "reuse_map",
    "engagement_hypothesis",
    "monetization_hypothesis",
    "estimates",
    "burdens",
    "hard_gates",
    "scores",
    "experiment",
}


def read_json(path: Path, errors: list[str]) -> dict[str, Any]:
    try:
        data = json.loads(path.read_text(encoding="utf-8"))
    except FileNotFoundError:
        errors.append(f"Missing {path}")
        return {}
    except json.JSONDecodeError as exc:
        errors.append(f"Invalid JSON in {path}: {exc}")
        return {}
    if not isinstance(data, dict):
        errors.append(f"Expected object in {path}")
        return {}
    return data


def require_text(obj: dict[str, Any], key: str, label: str, errors: list[str]) -> None:
    if not isinstance(obj.get(key), str) or not obj[key].strip():
        errors.append(f"{label}.{key} must be non-empty text")


def validate_range(value: Any, label: str, errors: list[str], minimum: float = 0, maximum: float | None = None) -> None:
    if not isinstance(value, dict):
        errors.append(f"{label} must be an estimate object")
        return
    low, high = value.get("min"), value.get("max")
    if not isinstance(low, (int, float)) or not isinstance(high, (int, float)):
        errors.append(f"{label} needs numeric min and max")
    elif low < minimum or high < low or (maximum is not None and high > maximum):
        errors.append(f"{label} has an invalid range")
    if value.get("confidence") not in {"low", "medium", "high"}:
        errors.append(f"{label}.confidence must be low, medium, or high")
    require_text(value, "basis", label, errors)


def validate_candidate(candidate: Any, index: int, strict: bool, errors: list[str], warnings: list[str]) -> str | None:
    label = f"candidates[{index}]"
    if not isinstance(candidate, dict):
        errors.append(f"{label} must be an object")
        return None
    missing = sorted(REQUIRED_CANDIDATE - set(candidate))
    if missing:
        errors.append(f"{label} missing: {', '.join(missing)}")
    for key in ("id", "title", "one_sentence_hook", "defining_mechanic", "primary_objective", "intended_tradeoff"):
        require_text(candidate, key, label, errors)
    for key in ("core_loop", "player_decisions"):
        value = candidate.get(key)
        if not isinstance(value, list) or len(value) < 2 or not all(isinstance(item, str) and item.strip() for item in value):
            errors.append(f"{label}.{key} must contain at least two text items")

    gates = candidate.get("hard_gates")
    if not isinstance(gates, dict):
        errors.append(f"{label}.hard_gates must be an object")
    else:
        for gate in sorted(GATES):
            result = gates.get(gate)
            if not isinstance(result, dict) or result.get("status") not in {"pass", "fail", "unknown"}:
                errors.append(f"{label}.hard_gates.{gate} needs pass, fail, or unknown status")
                continue
            require_text(result, "basis", f"{label}.hard_gates.{gate}", errors)
            if strict and result.get("status") == "fail":
                errors.append(f"{label} is a finalist but fails {gate}")
            if result.get("status") == "unknown":
                warnings.append(f"{label} has unknown gate: {gate}")

    scores = candidate.get("scores")
    if not isinstance(scores, dict):
        errors.append(f"{label}.scores must be an object")
    else:
        for score in sorted(SCORES):
            entry = scores.get(score)
            if not isinstance(entry, dict) or not isinstance(entry.get("value"), int) or not 1 <= entry["value"] <= 5:
                errors.append(f"{label}.scores.{score}.value must be an integer from 1 to 5")
                continue
            require_text(entry, "basis", f"{label}.scores.{score}", errors)

    estimates = candidate.get("estimates")
    if not isinstance(estimates, dict):
        errors.append(f"{label}.estimates must be an object")
    else:
        validate_range(estimates.get("prototype_days"), f"{label}.estimates.prototype_days", errors)
        validate_range(estimates.get("release_days"), f"{label}.estimates.release_days", errors)
        validate_range(estimates.get("reuse_percent"), f"{label}.estimates.reuse_percent", errors, 0, 100)

    burdens = candidate.get("burdens")
    burden_keys = {"content", "technical", "operating_maintenance", "multiplayer_population", "market_uncertainty"}
    if not isinstance(burdens, dict):
        errors.append(f"{label}.burdens must be an object")
    else:
        for key in sorted(burden_keys):
            if burdens.get(key) not in {"low", "medium", "high", "unknown"}:
                errors.append(f"{label}.burdens.{key} must be low, medium, high, or unknown")

    experiment = candidate.get("experiment")
    experiment_keys = {"largest_uncertainty", "smallest_playable_test", "evidence", "continue_threshold", "revise_signal", "kill_or_merge_condition", "max_days"}
    if not isinstance(experiment, dict):
        errors.append(f"{label}.experiment must be an object")
    else:
        for key in sorted(experiment_keys - {"max_days"}):
            require_text(experiment, key, f"{label}.experiment", errors)
        if not isinstance(experiment.get("max_days"), (int, float)) or experiment["max_days"] <= 0:
            errors.append(f"{label}.experiment.max_days must be positive")

    return candidate.get("id") if isinstance(candidate.get("id"), str) else None


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("project_root", type=Path)
    parser.add_argument("--strict", action="store_true")
    args = parser.parse_args()

    root = args.project_root.resolve()
    errors: list[str] = []
    warnings: list[str] = []
    portfolio = read_json(root / "ideation" / "game-portfolio.json", errors)
    decision = read_json(root / "ideation" / "idea-decision.json", errors)

    if portfolio.get("schema_version") != 1:
        errors.append("game-portfolio.json schema_version must be 1")
    if portfolio.get("objective") != OBJECTIVE:
        errors.append("game-portfolio.json has the wrong objective")
    if decision.get("schema_version") != 1:
        errors.append("idea-decision.json schema_version must be 1")
    if decision.get("objective") != OBJECTIVE:
        errors.append("idea-decision.json has the wrong objective")
    if decision.get("mode") not in MODES:
        errors.append("idea-decision.json mode is invalid")
    if decision.get("status") not in STATUSES:
        errors.append("idea-decision.json status is invalid")

    research = decision.get("platform_research")
    if not isinstance(research, dict) or research.get("status") not in {"completed", "blocked", "not_needed"}:
        errors.append("platform_research needs completed, blocked, or not_needed status")
    elif research.get("status") == "completed":
        if not research.get("checked_at"):
            errors.append("completed platform_research needs checked_at")
        sources = research.get("official_sources")
        if not isinstance(sources, list) or not sources:
            errors.append("completed platform_research needs official_sources")
    elif research.get("status") == "blocked":
        require_text(research, "blocked_reason", "platform_research", errors)
        warnings.append("Current platform research is blocked; lower market confidence")

    candidates = decision.get("candidates")
    if not isinstance(candidates, list):
        errors.append("candidates must be a list")
        candidates = []
    if args.strict:
        mode = decision.get("mode")
        if mode in {"evaluate-game", "audit"} and not 1 <= len(candidates) <= 4:
            errors.append("strict evaluation validation requires one to four candidates or directions")
        elif mode == "compare" and not 2 <= len(candidates) <= 5:
            errors.append("strict comparison validation requires two to five candidates")
        elif mode not in {"evaluate-game", "audit", "compare"} and not 3 <= len(candidates) <= 5:
            errors.append("strict ideation validation requires three to five finalists")

    ids: list[str] = []
    for index, candidate in enumerate(candidates):
        candidate_id = validate_candidate(candidate, index, args.strict, errors, warnings)
        if candidate_id:
            ids.append(candidate_id)
    if len(ids) != len(set(ids)):
        errors.append("candidate IDs must be unique")

    ranking = decision.get("ranking")
    if not isinstance(ranking, dict):
        errors.append("ranking must be an object")
    else:
        for key in sorted(RANKINGS):
            value = ranking.get(key)
            if args.strict and value not in ids:
                errors.append(f"ranking.{key} must reference a finalist")
        if args.strict:
            require_text(ranking, "rationale", "ranking", errors)

    selection = decision.get("selection")
    if not isinstance(selection, dict) or selection.get("status") not in {"awaiting_user", "selected", "revised", "merged", "rejected"}:
        errors.append("selection.status is invalid")
    elif selection.get("status") == "selected" and selection.get("selected_candidate_id") not in ids:
        errors.append("selected candidate must reference a finalist")

    handoff = decision.get("prototype_handoff")
    if not isinstance(handoff, dict):
        errors.append("prototype_handoff must be an object")
    elif isinstance(selection, dict) and selection.get("status") == "selected":
        selected_id = selection.get("selected_candidate_id")
        if handoff.get("selected_candidate_id") != selected_id:
            errors.append("prototype_handoff must reference the selected candidate")
        for key in (
            "immutable_hook",
            "prototype_question",
            "foundation",
            "representative_environment",
            "pc_control_intent",
            "mobile_control_intent",
        ):
            require_text(handoff, key, "prototype_handoff", errors)
        for key in (
            "core_rules",
            "minimum_content",
            "success_observations",
            "revise_or_kill_observations",
            "explicit_exclusions",
        ):
            value = handoff.get(key)
            if not isinstance(value, list) or not value or not all(isinstance(item, str) and item.strip() for item in value):
                errors.append(f"prototype_handoff.{key} must contain text items")
        reuse_map = handoff.get("reuse_map")
        if not isinstance(reuse_map, dict):
            errors.append("prototype_handoff.reuse_map must be an object")
        else:
            for key in ("keep", "change", "disable", "add"):
                if not isinstance(reuse_map.get(key), list):
                    errors.append(f"prototype_handoff.reuse_map.{key} must be a list")
        unresolved = handoff.get("unresolved_non_core_choices")
        if not isinstance(unresolved, list):
            errors.append("prototype_handoff.unresolved_non_core_choices must be a list")

    if errors:
        print("INVALID")
        for error in errors:
            print(f"ERROR: {error}")
        for warning in warnings:
            print(f"WARNING: {warning}")
        return 1

    print("VALID")
    print(f"Finalists: {len(candidates)}")
    for warning in warnings:
        print(f"WARNING: {warning}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
