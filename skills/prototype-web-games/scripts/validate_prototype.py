#!/usr/bin/env python3
"""Validate structured design, implementation, playtesting, and polish evidence."""

from __future__ import annotations

import argparse
import json
import struct
import sys
from pathlib import Path


PASS = "passed"
VALID_STATUSES = {PASS, "failed", "not_run", "not_applicable"}
CHECKS = {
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
}


class Report:
    def __init__(self) -> None:
        self.errors: list[str] = []
        self.warnings: list[str] = []
        self.passes: list[str] = []

    def error(self, message: str) -> None:
        self.errors.append(message)

    def warn(self, message: str) -> None:
        self.warnings.append(message)

    def ok(self, message: str) -> None:
        self.passes.append(message)


def read_json(path: Path, report: Report) -> dict:
    if not path.is_file():
        report.error(f"missing {path}")
        return {}
    try:
        value = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        report.error(f"invalid JSON in {path}: {exc}")
        return {}
    if not isinstance(value, dict):
        report.error(f"{path} must contain a JSON object")
        return {}
    return value


def nested(data: dict, dotted: str) -> object | None:
    value: object = data
    for key in dotted.split("."):
        if not isinstance(value, dict) or key not in value:
            return None
        value = value[key]
    return value


def require_text(data: dict, dotted: str, report: Report) -> str:
    value = nested(data, dotted)
    if not isinstance(value, str) or not value.strip():
        report.error(f"field {dotted} must be non-empty text")
        return ""
    return value.strip()


def require_true(data: dict, dotted: str, report: Report) -> None:
    if nested(data, dotted) is not True:
        report.error(f"field {dotted} must be true")


def require_enum(data: dict, dotted: str, allowed: set[str], report: Report) -> str:
    value = nested(data, dotted)
    if not isinstance(value, str) or value not in allowed:
        report.error(f"field {dotted} must be one of {', '.join(sorted(allowed))}")
        return ""
    return value


def require_string_list(
    data: dict,
    dotted: str,
    report: Report,
    minimum: int = 1,
    allow_empty: bool = False,
) -> list[str]:
    value = nested(data, dotted)
    if not isinstance(value, list) or not all(isinstance(item, str) and item.strip() for item in value):
        report.error(f"field {dotted} must be a list of non-empty strings")
        return []
    if not allow_empty and len(value) < minimum:
        report.error(f"field {dotted} must contain at least {minimum} item(s)")
    return value


def number_at_least(value: object, minimum: float, label: str, report: Report) -> None:
    try:
        number = float(value)
    except (TypeError, ValueError):
        report.error(f"{label} must be a number")
        return
    if number < minimum:
        report.error(f"{label} must be at least {minimum:g}")


def check_package_scripts(root: Path, report: Report) -> None:
    package = root / "package.json"
    if not package.is_file():
        return
    data = read_json(package, report)
    scripts = data.get("scripts", {}) if isinstance(data, dict) else {}
    if not isinstance(scripts, dict):
        report.error("package.json scripts must be an object")
        return
    if "build" not in scripts:
        report.error("package.json must define a build script")
    if not ({"lint", "typecheck"} & set(scripts)):
        report.error("package.json must define lint or typecheck")
    if not ({"test", "test:e2e", "e2e"} & set(scripts)):
        report.error("package.json must define test, test:e2e, or e2e")


def check_build_output(root: Path, contract: dict, report: Report) -> None:
    output = nested(contract, "build.outputDirectory")
    if not isinstance(output, str) or not output.strip():
        report.error("field build.outputDirectory must be non-empty text")
        return
    path = root / output
    if not path.is_dir():
        report.error(f"build output directory does not exist: {output}")
        return
    files = [item for item in path.rglob("*") if item.is_file()]
    if not files:
        report.error(f"build output directory is empty: {output}")
        return
    size = sum(item.stat().st_size for item in files) / (1024 * 1024)
    report.ok(f"build output contains {len(files)} files, {size:.2f}MB total")


def image_dimensions(path: Path) -> tuple[int, int] | None:
    try:
        data = path.read_bytes()
    except OSError:
        return None
    if data.startswith(b"\x89PNG\r\n\x1a\n") and len(data) >= 24:
        return struct.unpack(">II", data[16:24])
    if data.startswith(b"\xff\xd8"):
        index = 2
        while index + 9 < len(data):
            if data[index] != 0xFF:
                index += 1
                continue
            marker = data[index + 1]
            index += 2
            if marker in {0xD8, 0xD9}:
                continue
            if index + 2 > len(data):
                break
            length = struct.unpack(">H", data[index:index + 2])[0]
            if marker in {
                0xC0, 0xC1, 0xC2, 0xC3, 0xC5, 0xC6, 0xC7,
                0xC9, 0xCA, 0xCB, 0xCD, 0xCE, 0xCF,
            } and index + 7 <= len(data):
                height, width = struct.unpack(">HH", data[index + 3:index + 7])
                return width, height
            index += length
    return None


def check_contract(contract: dict, report: Report) -> None:
    if contract.get("schemaVersion") != 1:
        report.error("game-prototype.json schemaVersion must be 1")

    for field in (
        "concept.originalPrompt",
        "concept.workingTitle",
        "concept.interpretation",
        "concept.hook",
        "concept.testQuestion",
        "game.genre",
        "game.perspective",
        "game.objective",
        "game.failureCondition",
        "game.victoryCondition",
        "presentation.visualStyle",
        "presentation.typography",
        "presentation.audioMood",
        "presentation.signatureEffect",
        "build.command",
        "build.outputDirectory",
    ):
        require_text(contract, field, report)

    require_enum(contract, "game.timeModel", {"real_time", "turn_based", "hybrid"}, report)
    orientation = require_enum(contract, "platform.orientation", {"landscape", "portrait", "responsive"}, report)
    foundation_mode = require_enum(contract, "foundation.mode", {"scratch", "existing"}, report)

    require_string_list(contract, "concept.designPillars", report, 1)
    require_string_list(contract, "concept.assumptions", report, 0, allow_empty=True)
    unresolved = nested(contract, "concept.unresolvedQuestions")
    if not isinstance(unresolved, list):
        report.error("field concept.unresolvedQuestions must be a list")
    elif unresolved:
        report.error("concept.unresolvedQuestions must be empty before implementation is complete")

    for field, minimum in (
        ("game.playerActions", 1),
        ("game.coreLoop", 3),
        ("game.resolutionOrder", 1),
        ("game.progression", 1),
        ("game.tunableParameters", 1),
        ("game.minimumContent", 1),
        ("game.excludedFeatures", 1),
        ("platform.desktopControls", 1),
        ("platform.mobileControls", 1),
        ("presentation.palette", 3),
    ):
        require_string_list(contract, field, report, minimum)

    number_at_least(nested(contract, "game.targetSessionMinutes"), 1, "game.targetSessionMinutes", report)
    require_true(contract, "platform.supportsDesktop", report)
    require_true(contract, "platform.supportsMobile", report)
    require_true(contract, "architecture.normalizedInputActions", report)
    require_true(contract, "architecture.rulesSeparatedFromRendering", report)
    require_true(contract, "architecture.gameSpecificRulesIsolated", report)

    feedback = nested(contract, "presentation.feedbackEvents")
    if not isinstance(feedback, list) or len(feedback) < 4:
        report.error("presentation.feedbackEvents must contain at least 4 event definitions")
    else:
        for index, item in enumerate(feedback):
            if not isinstance(item, dict):
                report.error(f"feedbackEvents[{index}] must be an object")
                continue
            for key in ("event", "visual", "audio"):
                if not isinstance(item.get(key), str) or not item[key].strip():
                    report.error(f"feedbackEvents[{index}].{key} must be non-empty text")

    reuse = nested(contract, "foundation.reuseMap")
    if not isinstance(reuse, dict):
        report.error("foundation.reuseMap must be an object")
    else:
        for key in ("keep", "change", "disable", "add"):
            value = reuse.get(key)
            if not isinstance(value, list) or not all(isinstance(item, str) and item.strip() for item in value):
                report.error(f"foundation.reuseMap.{key} must be a list of non-empty strings")
        if foundation_mode == "existing":
            for field in ("foundation.name", "foundation.location", "foundation.revision"):
                require_text(contract, field, report)
            if not reuse.get("keep"):
                report.error("existing foundation requires at least one keep item")
            if not reuse.get("add"):
                report.error("existing foundation requires at least one add item")

    if orientation:
        report.ok(f"prototype declares {orientation} orientation")


def require_passes(mapping: dict, names: set[str], label: str, report: Report) -> None:
    for name in sorted(names):
        value = mapping.get(name)
        if value not in VALID_STATUSES:
            report.error(f"{label} {name} has invalid or missing status")
        elif value != PASS:
            report.error(f"{label} {name} is {value}, expected passed")


def check_playtest(root: Path, contract: dict, evidence: dict, report: Report) -> None:
    if evidence.get("schemaVersion") != 1:
        report.error("playtest-report.json schemaVersion must be 1")
    if not isinstance(evidence.get("testedSource"), str) or not evidence["testedSource"].strip():
        report.error("playtest testedSource must be non-empty")

    sessions = evidence.get("sessions", {})
    if not isinstance(sessions, dict):
        report.error("playtest sessions must be an object")
        sessions = {}
    for stage in ("functional", "postPolish"):
        values = sessions.get(stage, {}) if isinstance(sessions, dict) else {}
        if not isinstance(values, dict):
            report.error(f"sessions.{stage} must be an object")
            values = {}
        for metric in ("desktop", "mobile", "completedLoops"):
            number_at_least(values.get(metric), 1, f"sessions.{stage}.{metric}", report)

    checks = evidence.get("checks", {})
    if not isinstance(checks, dict):
        report.error("playtest checks must be an object")
        checks = {}
    require_passes(checks, CHECKS, "check", report)

    viewports = evidence.get("viewports", {})
    if not isinstance(viewports, dict):
        report.error("playtest viewports must be an object")
        viewports = {}
    required = {"1920x1080", "1366x768"}
    orientation = nested(contract, "platform.orientation")
    if orientation in {"landscape", "responsive"}:
        required.add("844x390")
    if orientation in {"portrait", "responsive"}:
        required.add("390x844")
    for viewport in sorted(required):
        if viewports.get(viewport) != PASS:
            report.error(f"viewport {viewport} is not passed")

    notes = evidence.get("playtestNotes")
    if not isinstance(notes, list):
        report.error("playtestNotes must be a list")
        notes = []
    found_stages: set[str] = set()
    for index, item in enumerate(notes):
        if not isinstance(item, dict):
            report.error(f"playtestNotes[{index}] must be an object")
            continue
        stage = item.get("stage")
        if stage in {"functional", "post_polish"}:
            found_stages.add(stage)
        else:
            report.error(f"playtestNotes[{index}].stage is invalid")
        for key in ("observation", "action", "result"):
            if not isinstance(item.get(key), str) or not item[key].strip():
                report.error(f"playtestNotes[{index}].{key} must be non-empty text")
    for stage in ("functional", "post_polish"):
        if stage not in found_stages:
            report.error(f"playtestNotes requires at least one {stage} entry")

    decision = evidence.get("decision")
    if decision not in {"awaiting_user", "continue", "revise", "kill", "merge"}:
        report.error("playtest decision is invalid")

    artifacts = evidence.get("artifacts")
    if not isinstance(artifacts, list):
        report.error("artifacts must be a list")
        artifacts = []
    seen_types: set[str] = set()
    for index, item in enumerate(artifacts):
        if not isinstance(item, dict):
            report.error(f"artifacts[{index}] must be an object")
            continue
        artifact_type = item.get("type")
        path_value = item.get("path")
        if isinstance(artifact_type, str):
            seen_types.add(artifact_type)
        if not isinstance(path_value, str) or not path_value.strip():
            report.error(f"artifacts[{index}].path must be non-empty text")
            continue
        artifact_path = root / path_value
        if not artifact_path.is_file():
            report.error(f"artifact does not exist: {path_value}")
        elif artifact_type in {"desktop_screenshot", "mobile_screenshot"}:
            dimensions = image_dimensions(artifact_path)
            if dimensions is None:
                report.error(f"screenshot artifact is not a valid PNG or JPEG: {path_value}")
            else:
                report.ok(f"{artifact_type} is a valid {dimensions[0]}x{dimensions[1]} image")
    for required_type in ("desktop_screenshot", "mobile_screenshot"):
        if required_type not in seen_types:
            report.error(f"artifacts must include {required_type}")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("project_root", type=Path)
    parser.add_argument("--strict", action="store_true")
    args = parser.parse_args()

    root = args.project_root.resolve()
    report = Report()
    contract = read_json(root / "prototype" / "game-prototype.json", report)
    evidence = read_json(root / "prototype" / "playtest-report.json", report)

    if contract:
        check_contract(contract, report)
        check_package_scripts(root, report)
        check_build_output(root, contract, report)
        check_playtest(root, contract, evidence, report)

    print(f"PASS: {len(report.passes)}")
    for item in report.passes:
        print(f"  [PASS] {item}")
    print(f"WARN: {len(report.warnings)}")
    for item in report.warnings:
        print(f"  [WARN] {item}")
    print(f"ERROR: {len(report.errors)}")
    for item in report.errors:
        print(f"  [ERROR] {item}")

    if report.errors or (args.strict and report.warnings):
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
