#!/usr/bin/env python3
"""Validate a schema-v2 prototype-to-publication web-game release."""

from __future__ import annotations

import argparse
import json
import shutil
import struct
import subprocess
import sys
from pathlib import Path
from urllib.parse import urlparse
from urllib.request import Request, urlopen


PASS = "passed"
APPROVED = "approved"
VALID_STATUSES = {PASS, "failed", "not_run", "not_applicable"}
VALID_APPROVALS = {APPROVED, "pending", "not_applicable"}
CORE_CHECKS = {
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
}
CRAZY_VIEWPORTS = {
    "907x510",
    "1216x684",
    "1077x606",
    "1920x1080",
    "1536x864",
    "1280x720",
    "800x450",
    "1080x607",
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
        report.error(f"manifest field {dotted} must be non-empty")
        return ""
    return value.strip()


def require_true(data: dict, dotted: str, report: Report) -> None:
    if nested(data, dotted) is not True:
        report.error(f"manifest field {dotted} must be true")


def require_enum(data: dict, dotted: str, allowed: set[str], report: Report) -> str:
    value = nested(data, dotted)
    if not isinstance(value, str) or value not in allowed:
        report.error(f"manifest field {dotted} must be one of {', '.join(sorted(allowed))}")
        return ""
    return value


def number_at_least(value: object, minimum: float, label: str, report: Report) -> None:
    try:
        number = float(value)
    except (TypeError, ValueError):
        report.error(f"{label} must be a number")
        return
    if number < minimum:
        report.error(f"{label} must be at least {minimum:g}")


def target_enabled(manifest: dict, target: str) -> bool:
    value = nested(manifest, f"targets.{target}.enabled")
    return value is True


def check_url(value: str, label: str, report: Report, check_live: bool) -> None:
    parsed = urlparse(value)
    if parsed.scheme != "https" or not parsed.netloc:
        report.error(f"{label} must be an https URL")
        return
    if not check_live:
        return
    try:
        request = Request(value, method="HEAD", headers={"User-Agent": "ship-web-games-validator"})
        with urlopen(request, timeout=10) as response:
            if response.status >= 400:
                report.error(f"{label} returned HTTP {response.status}")
            else:
                report.ok(f"{label} responded")
    except Exception as exc:
        report.error(f"{label} could not be reached: {exc}")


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


def check_image(root: Path, relative: str, expected: tuple[int, int], report: Report) -> None:
    path = root / relative
    if not path.is_file():
        report.error(f"missing image {relative}")
        return
    actual = image_dimensions(path)
    if actual != expected:
        report.error(f"{relative} is {actual}, expected {expected}")
        return
    report.ok(f"{relative} dimensions verified")


def check_nonempty_file(root: Path, relative: str, report: Report) -> None:
    path = root / relative
    if not path.is_file() or path.stat().st_size == 0:
        report.error(f"missing or empty {relative}")
    else:
        report.ok(f"{relative} present")


def check_meaningful_markdown(root: Path, relative: str, report: Report) -> None:
    path = root / relative
    if not path.is_file():
        report.error(f"missing {relative}")
        return
    try:
        content = path.read_text(encoding="utf-8")
    except OSError as exc:
        report.error(f"could not read {relative}: {exc}")
        return
    body = "\n".join(
        line for line in content.splitlines() if line.strip() and not line.lstrip().startswith("#")
    ).strip()
    if not body:
        report.error(f"{relative} still contains only a placeholder heading")
        return
    report.ok(f"{relative} contains listing content")


def ffprobe_video(path: Path) -> tuple[float, int, int] | None:
    executable = shutil.which("ffprobe")
    if not executable:
        return None
    result = subprocess.run(
        [
            executable,
            "-v", "error",
            "-show_entries", "format=duration",
            "-show_entries", "stream=codec_type,width,height",
            "-of", "json",
            str(path),
        ],
        capture_output=True,
        text=True,
        check=False,
    )
    if result.returncode != 0:
        return None
    try:
        data = json.loads(result.stdout)
        duration = float(data["format"]["duration"])
        stream = next(item for item in data["streams"] if item.get("codec_type") == "video")
        return duration, int(stream["width"]), int(stream["height"])
    except (KeyError, ValueError, StopIteration, TypeError, json.JSONDecodeError):
        return None


def check_video(
    root: Path,
    relative: str,
    expected: tuple[int, int],
    report: Report,
    strict: bool,
) -> None:
    path = root / relative
    if not path.is_file():
        report.error(f"missing video {relative}")
        return
    if path.stat().st_size > 50 * 1024 * 1024:
        report.error(f"{relative} exceeds 50MB")
    probe = ffprobe_video(path)
    if probe is None:
        message = f"could not verify duration/resolution for {relative}; install ffprobe"
        (report.error if strict else report.warn)(message)
        return
    duration, width, height = probe
    valid = True
    if not 15 <= duration <= 20.1:
        report.error(f"{relative} duration is {duration:.2f}s, expected 15-20s")
        valid = False
    if (width, height) != expected:
        report.error(f"{relative} is {width}x{height}, expected {expected[0]}x{expected[1]}")
        valid = False
    if valid:
        report.ok(f"{relative} video properties verified")


def check_package_scripts(root: Path, report: Report) -> None:
    package = root / "package.json"
    if not package.is_file():
        report.warn("package.json not found; validate engine-specific commands manually")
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


def check_build_output(root: Path, manifest: dict, report: Report, crazygames: bool) -> None:
    output = nested(manifest, "build.outputDirectory")
    if not isinstance(output, str) or not output.strip():
        report.error("manifest build.outputDirectory must be non-empty")
        return
    path = root / output
    if not path.is_dir():
        report.error(f"build output directory does not exist: {output}")
        return
    files = [item for item in path.rglob("*") if item.is_file()]
    size = sum(item.stat().st_size for item in files)
    size_mb = size / (1024 * 1024)
    report.ok(f"build output contains {len(files)} files, {size_mb:.2f}MB total")
    if crazygames:
        if len(files) > 1500:
            report.error(f"CrazyGames bundle has {len(files)} files; maximum is 1500")
        if size_mb > 250:
            report.error(f"CrazyGames total bundle is {size_mb:.2f}MB; maximum is 250MB")
        if size_mb > 50:
            report.error(f"conservative initial download is above 50MB: {size_mb:.2f}MB")
        elif bool(nested(manifest, "targets.crazygames.mobileHomepageTarget")) and size_mb > 20:
            report.warn(f"bundle is above the 20MB mobile-homepage target: {size_mb:.2f}MB")


def require_status(mapping: dict, name: str, expected: str, label: str, report: Report) -> None:
    value = mapping.get(name)
    valid = VALID_APPROVALS if label == "approval" else VALID_STATUSES
    if value not in valid:
        report.error(f"{label} {name} has invalid or missing status")
    elif value != expected:
        report.error(f"{label} {name} is {value}, expected {expected}")


def check_qa(manifest: dict, qa: dict, selected: set[str], report: Report) -> None:
    if qa.get("schemaVersion") != 2:
        report.error("qa-report.json schemaVersion must be 2")

    tested_commit = qa.get("testedCommit")
    release_commit = nested(manifest, "source.releaseCommit")
    if not isinstance(tested_commit, str) or not tested_commit.strip():
        report.error("qa testedCommit must be non-empty")
    elif tested_commit != release_commit:
        report.error("qa testedCommit must match source.releaseCommit")

    sessions = qa.get("manualSessions", {})
    if not isinstance(sessions, dict):
        report.error("qa manualSessions must be an object")
        sessions = {}
    for name in ("desktop", "mobile", "freshTutorial", "replayReconstruction"):
        number_at_least(sessions.get(name), 1, f"manualSessions.{name}", report)

    checks = qa.get("checks", {})
    if not isinstance(checks, dict):
        report.error("qa checks must be an object")
        checks = {}
    for name in sorted(CORE_CHECKS):
        require_status(checks, name, PASS, "check", report)

    conditional = qa.get("conditionalChecks", {})
    if not isinstance(conditional, dict):
        report.error("qa conditionalChecks must be an object")
        conditional = {}
    if bool(nested(manifest, "capabilities.audio")):
        require_status(conditional, "audio_mute", PASS, "check", report)
    if bool(nested(manifest, "capabilities.saving")):
        require_status(conditional, "save_reload", PASS, "check", report)
    if bool(nested(manifest, "capabilities.multiplayer")):
        for name in ("multiplayer_two_client", "multiplayer_disconnect", "multiplayer_authority"):
            require_status(conditional, name, PASS, "check", report)

    viewports = qa.get("viewports", {})
    if not isinstance(viewports, dict):
        report.error("qa viewports must be an object")
        viewports = {}
    required_viewports = {"1920x1080", "1366x768"}
    orientation = nested(manifest, "game.orientation")
    if orientation in {"landscape", "responsive"}:
        required_viewports.add("844x390")
    if orientation in {"portrait", "responsive"}:
        required_viewports.add("390x844")
    if "crazygames" in selected:
        required_viewports |= CRAZY_VIEWPORTS
    for viewport in sorted(required_viewports):
        if viewports.get(viewport) != PASS:
            report.error(f"viewport {viewport} is not passed")

    approvals = qa.get("approvals", {})
    if not isinstance(approvals, dict):
        report.error("qa approvals must be an object")
        approvals = {}
    for name in ("branding", "onboarding", "desktop_mobile"):
        require_status(approvals, name, APPROVED, "approval", report)

    if "website" in selected:
        for name in ("website_catalog_entry", "website_production_smoke", "website_deployed_commit"):
            require_status(conditional, name, PASS, "check", report)
        for name in ("website_listing", "website_publication"):
            require_status(approvals, name, APPROVED, "approval", report)

    if "crazygames" in selected:
        for name in ("crazygames_preview_desktop", "crazygames_preview_mobile"):
            require_status(conditional, name, PASS, "check", report)
        for name in ("crazygames_media", "crazygames_listing"):
            require_status(approvals, name, APPROVED, "approval", report)
        phase = nested(manifest, "targets.crazygames.phase")
        if phase == "full":
            for name in ("crazygames_sdk", "crazygames_gameplay_events", "crazygames_ad_fallback"):
                require_status(conditional, name, PASS, "check", report)
            if bool(nested(manifest, "capabilities.saving")):
                require_status(conditional, "crazygames_save", PASS, "check", report)
        state = nested(manifest, "targets.crazygames.state")
        if state in {"submitted", "live"}:
            require_status(approvals, "crazygames_submission", APPROVED, "approval", report)


def check_core_manifest(manifest: dict, report: Report) -> None:
    if manifest.get("schemaVersion") != 2:
        report.error("game-release.json schemaVersion must be 2")

    for field in (
        "game.title",
        "game.slug",
        "game.version",
        "game.shortDescription",
        "game.longDescription",
        "source.repositoryUrl",
        "source.productionBranch",
        "source.releaseCommit",
        "build.command",
        "build.outputDirectory",
        "telemetry.bytebrew.dashboardAppUrl",
        "telemetry.bytebrew.appIdConfigName",
        "telemetry.bytebrew.sdkKeyConfigName",
        "telemetry.replay.formatVersion",
        "telemetry.replay.storageProvider",
        "telemetry.replay.replayViewer",
    ):
        require_text(manifest, field, report)

    require_enum(manifest, "game.publicStatus", {"prototype", "beta", "live"}, report)
    require_enum(manifest, "game.orientation", {"landscape", "portrait", "responsive"}, report)
    require_enum(
        manifest,
        "game.tutorialMode",
        {"contextual", "interactive", "guided_first_level", "controls_and_practice"},
        report,
    )
    tags = nested(manifest, "game.tags")
    if not isinstance(tags, list) or not tags or not all(isinstance(item, str) and item.strip() for item in tags):
        report.error("manifest game.tags must be a non-empty list of strings")

    require_true(manifest, "game.supportsDesktop", report)
    require_true(manifest, "game.supportsMobile", report)
    require_true(manifest, "telemetry.bytebrew.required", report)
    require_true(manifest, "telemetry.bytebrew.appCreated", report)
    require_true(manifest, "telemetry.bytebrew.eventsVerified", report)
    require_true(manifest, "telemetry.replay.required", report)
    require_true(manifest, "telemetry.replay.privacyReviewed", report)
    require_enum(manifest, "telemetry.replay.recordingCoverage", {"all"}, report)
    number_at_least(nested(manifest, "telemetry.replay.retentionDays"), 1, "telemetry.replay.retentionDays", report)

    repository_url = nested(manifest, "source.repositoryUrl")
    if isinstance(repository_url, str):
        check_url(repository_url, "source.repositoryUrl", report, False)
    dashboard_url = nested(manifest, "telemetry.bytebrew.dashboardAppUrl")
    if isinstance(dashboard_url, str):
        check_url(dashboard_url, "telemetry.bytebrew.dashboardAppUrl", report, False)


def check_website(root: Path, manifest: dict, report: Report, check_urls: bool) -> None:
    state = require_enum(manifest, "targets.website.state", {"published"}, report)
    for field in (
        "targets.website.vercelProject",
        "targets.website.productionUrl",
        "targets.website.deployedCommit",
        "targets.website.catalogRepositoryUrl",
        "targets.website.catalogEntryId",
    ):
        require_text(manifest, field, report)
    deployed = nested(manifest, "targets.website.deployedCommit")
    if deployed != nested(manifest, "source.releaseCommit"):
        report.error("website deployedCommit must match source.releaseCommit")
    production_url = nested(manifest, "targets.website.productionUrl")
    if isinstance(production_url, str):
        check_url(production_url, "website production URL", report, check_urls)
    catalog_url = nested(manifest, "targets.website.catalogRepositoryUrl")
    if isinstance(catalog_url, str):
        check_url(catalog_url, "website catalogue repository URL", report, False)
    if state:
        check_image(root, "release/website/app-icon-512.png", (512, 512), report)
        check_image(root, "release/website/app-icon-192.png", (192, 192), report)
        check_image(root, "release/website/social-card-1200x630.png", (1200, 630), report)
        check_nonempty_file(root, "release/website/screenshots/desktop.png", report)
        check_nonempty_file(root, "release/website/screenshots/mobile.png", report)


def check_crazygames(root: Path, manifest: dict, report: Report, strict: bool) -> None:
    state = require_enum(
        manifest,
        "targets.crazygames.state",
        {"ready_for_review", "submitted", "live"},
        report,
    )
    phase = require_enum(manifest, "targets.crazygames.phase", {"basic", "full"}, report)
    require_text(manifest, "targets.crazygames.developerPortalGameId", report)
    if phase == "full" and str(nested(manifest, "targets.crazygames.sdkVersion")) != "3":
        report.error("CrazyGames Full target must use current HTML5 SDK v3")

    check_image(root, "release/crazygames/app-icon-512.png", (512, 512), report)
    check_image(root, "release/crazygames/covers/landscape-1920x1080.png", (1920, 1080), report)
    check_image(root, "release/crazygames/covers/portrait-800x1200.png", (800, 1200), report)
    check_image(root, "release/crazygames/covers/square-800x800.png", (800, 800), report)
    check_video(
        root,
        "release/crazygames/videos/landscape-1920x1080.mp4",
        (1920, 1080),
        report,
        strict,
    )
    check_video(
        root,
        "release/crazygames/videos/portrait-1080x1620.mp4",
        (1080, 1620),
        report,
        strict,
    )
    check_meaningful_markdown(root, "release/crazygames/description.md", report)
    check_meaningful_markdown(root, "release/crazygames/controls.md", report)

    listing = read_json(root / "release" / "crazygames" / "listing.json", report)
    if listing:
        for key in ("name", "shortDescription", "longDescription", "orientation"):
            if not isinstance(listing.get(key), str) or not listing[key].strip():
                report.error(f"CrazyGames listing field {key} must be non-empty")
        if listing.get("name") != nested(manifest, "game.title"):
            report.error("CrazyGames listing name must match game.title")
        if listing.get("orientation") != nested(manifest, "game.orientation"):
            report.error("CrazyGames listing orientation must match game.orientation")
        devices = listing.get("supportedDevices")
        if not isinstance(devices, list) or not {"desktop", "mobile"}.issubset(set(devices)):
            report.error("CrazyGames listing must include desktop and mobile supportedDevices")
        tags = listing.get("tags")
        if not isinstance(tags, list) or not tags:
            report.error("CrazyGames listing tags must be non-empty")

    if not state:
        report.error("CrazyGames listing is not ready")


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("project_root", type=Path)
    parser.add_argument("--target", choices=("all", "core", "website", "crazygames"), default="all")
    parser.add_argument("--strict", action="store_true")
    parser.add_argument("--check-urls", action="store_true")
    args = parser.parse_args()

    root = args.project_root.resolve()
    report = Report()
    manifest = read_json(root / "release" / "game-release.json", report)
    qa = read_json(root / "release" / "qa" / "qa-report.json", report)

    selected: set[str] = set()
    if manifest:
        if args.target == "all":
            selected = {name for name in ("website", "crazygames") if target_enabled(manifest, name)}
        elif args.target != "core":
            selected = {args.target}
            if not target_enabled(manifest, args.target):
                report.error(f"target {args.target} is not enabled in the manifest")

        check_core_manifest(manifest, report)
        check_package_scripts(root, report)
        check_build_output(root, manifest, report, "crazygames" in selected)
        check_qa(manifest, qa, selected, report)

        if "website" in selected:
            check_website(root, manifest, report, args.check_urls)
        if "crazygames" in selected:
            check_crazygames(root, manifest, report, args.strict)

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
