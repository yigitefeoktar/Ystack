#!/usr/bin/env python3
"""Compact data helper for the work-summary skill.

Uses only the Python standard library. Prints short, line-oriented output so the
agent spends tokens on the summary instead of raw JSON. State lives in
~/.ystack/work-summaries/ for the local user.
"""

import argparse
import calendar
import json
import re
import shutil
import subprocess
import sys
from datetime import datetime, timedelta, timezone
from pathlib import Path

HOME = Path.home() / ".ystack" / "work-summaries"
CACHE = HOME / "cache"
AREAS = HOME / "areas.json"
STATE = HOME / "state.json"
REPORTS = HOME / "reports"
MONTHS = {name.lower(): i for i, name in enumerate(calendar.month_name) if name}
MONTHS.update({name.lower(): i for i, name in enumerate(calendar.month_abbr) if name})

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")


# ---------- helpers ----------

def fail(message):
    print(f"ERROR: {message}", file=sys.stderr)
    raise SystemExit(1)


def local_now():
    return datetime.now().astimezone()


def parse_time(value):
    try:
        dt = datetime.fromisoformat(value.replace("Z", "+00:00"))
    except ValueError:
        fail(f"not an ISO time: {value}")
    return dt if dt.tzinfo else dt.astimezone()


def iso(dt):
    return dt.astimezone(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ")


def short(dt):
    return dt.astimezone().strftime("%b %d %H:%M")


def clip(text, limit=0):
    """Flatten whitespace and drop image embeds. limit 0 keeps the full text."""
    text = re.sub(r"!\[[^\]]*\]\([^)]*\)", "[image]", text or "")
    text = re.sub(r"\s+", " ", text).strip()
    return text if not limit or len(text) <= limit else text[: limit - 1].rstrip() + "…"


def read_json(path, default):
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except (FileNotFoundError, json.JSONDecodeError):
        return default


def write_json(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.with_suffix(".tmp")
    tmp.write_text(json.dumps(data, ensure_ascii=False, indent=1), encoding="utf-8")
    tmp.replace(path)


def safe_name(identifier):
    return re.sub(r"[^A-Za-z0-9_.-]", "_", identifier)


def run_ordinal(run_id):
    match = re.search(r"ordinal:(\d+)", run_id or "")
    return int(match.group(1)) if match else 0


def t3(*args):
    exe = shutil.which("t3")
    if not exe:
        fail("t3 CLI not found on this machine; use the T3 MCP tools instead")
    proc = subprocess.run([exe, *args], capture_output=True, text=True, encoding="utf-8", errors="replace")
    if proc.returncode != 0:
        fail(f"t3 {' '.join(args[:2])} failed: {clip(proc.stderr or proc.stdout, 300)}")
    try:
        return json.loads(proc.stdout)
    except json.JSONDecodeError:
        fail("t3 CLI did not return JSON; use the T3 MCP tools instead")


def sh(args, cwd=None):
    try:
        proc = subprocess.run(args, cwd=cwd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    except FileNotFoundError:
        return None
    return proc.stdout if proc.returncode == 0 else None


# ---------- range ----------

def start_of_day(dt):
    return dt.replace(hour=0, minute=0, second=0, microsecond=0)


def resolve_range(expr, now=None):
    now = now or local_now()
    text = expr.strip().lower()
    today = start_of_day(now)
    if text in {"today"}:
        return today, now, "today"
    if text == "yesterday":
        return today - timedelta(days=1), today, "yesterday"
    if text in {"this week", "week"}:
        return today - timedelta(days=today.weekday()), now, "this week"
    if text == "last week":
        start = today - timedelta(days=today.weekday() + 7)
        return start, start + timedelta(days=7), "last week"
    if text in {"this month", "month"}:
        return today.replace(day=1), now, "this month"
    if text == "last month":
        end = today.replace(day=1)
        return (end - timedelta(days=1)).replace(day=1), end, "last month"
    match = re.fullmatch(r"(?:last|past) (\d+) days?", text)
    if match:
        days = int(match.group(1))
        return today - timedelta(days=days - 1), now, f"last {days} days"
    match = re.fullmatch(r"(\d{4}-\d{2}-\d{2})\s*(?:\.\.|to)\s*(\d{4}-\d{2}-\d{2})", text)
    if match:
        start = start_of_day(parse_time(match.group(1)))
        end = start_of_day(parse_time(match.group(2))) + timedelta(days=1)
        return start, min(end, now), f"{match.group(1)} to {match.group(2)}"
    match = re.fullmatch(r"since (.+)", text)
    if match:
        start = parse_day(match.group(1), now)
        return start, now, f"since {start.strftime('%b %d %Y')}"
    fail(f"unknown range '{expr}'. Try today, yesterday, this week, last week, this month, "
         "last month, last 3 days, since November 19, since 2026-11-19, 2026-11-01..2026-11-30")


def parse_day(value, now):
    value = value.strip().rstrip(".")
    if re.fullmatch(r"\d{4}-\d{2}-\d{2}", value):
        return start_of_day(parse_time(value))
    match = re.fullmatch(r"([a-z]+)\.? (\d{1,2})(?:st|nd|rd|th)?(?:,? (\d{4}))?", value) or \
        re.fullmatch(r"(\d{1,2})(?:st|nd|rd|th)? ([a-z]+)(?:,? (\d{4}))?", value)
    if not match:
        fail(f"cannot read the date '{value}'")
    a, b, year = match.groups()
    month_name, day = (a, b) if a.isalpha() else (b, a)
    month = MONTHS.get(month_name)
    if not month:
        fail(f"unknown month '{month_name}'")
    year = int(year) if year else now.year
    start = now.replace(year=year, month=month, day=int(day), hour=0, minute=0, second=0, microsecond=0)
    if not match.group(3) and start > now:
        start = start.replace(year=year - 1)
    return start


def cmd_range(args):
    start, end, label = resolve_range(" ".join(args.expr))
    print(f"since={iso(start)} until={iso(end)} label=\"{label}\" local=\"{short(start)} → {short(end)}\"")


# ---------- local threads ----------

def cmd_threads(args):
    since, until = parse_time(args.since), parse_time(args.until)
    words = [w.lower() for w in args.grep or []]
    rows = []
    for spec in args.project:
        project_id, _, label = spec.partition("=")
        for thread in t3("thread", "list", "--project", project_id, "--json"):
            if thread["threadId"] in (args.exclude or []):
                continue
            created, updated = parse_time(thread["createdAt"]), parse_time(thread["updatedAt"])
            if updated < since or created > until:
                continue
            title = thread.get("title") or "(untitled)"
            rows.append((updated, created, label or project_id[:8], title, thread))
    rows.sort(key=lambda r: r[0], reverse=True)
    shown = rows[: args.limit] if args.limit else rows
    for updated, created, label, title, thread in shown:
        # "inside": every run falls in the range. "check": some runs may fall outside it,
        # so run times must be checked before using the thread.
        span = "inside" if created >= since and updated <= until else "check"
        flags = [thread.get("status", "?"), f"runs {run_ordinal(thread.get('latestRunId'))}", span]
        if thread.get("pullRequestCount"):
            flags.append(f"PRs {thread['pullRequestCount']}")
        if thread.get("settled"):
            flags.append("settled")
        if words and any(w in title.lower() for w in words):
            flags.append("title match")
        if thread.get("parentThreadId"):
            flags.append(f"child of {thread['parentThreadId']}")
        print(f"{short(updated)} | {label} | {clip(title)} | {', '.join(flags)} | {thread['threadId']}")
    hidden = len(rows) - len(shown)
    print(f"# {len(rows)} threads in range" + (f", {hidden} not shown (raise --limit)" if hidden else ""))


def cmd_messages(args):
    data = t3("thread", "show", args.thread, "--messages", str(args.max), "--json")
    thread = data.get("thread", {})
    runs = {}
    for message in data.get("messages", []):
        ordinal = run_ordinal(message.get("runId"))
        if ordinal < args.from_run or (args.to_run and ordinal > args.to_run):
            continue
        entry = runs.setdefault(ordinal, {"asks": [], "progress": [], "final": ""})
        text = message.get("text") or ""
        if not text.strip():
            continue
        if message.get("role") in ("user", "system"):
            entry["asks"].append((message.get("role"), text))
        elif message.get("role") == "assistant":
            if entry["final"]:
                entry["progress"].append(entry["final"])
            entry["final"] = text
    status = thread.get("status", "?")
    print(f"# {clip(thread.get('title', ''))} | runs {thread.get('runCount', '?')} | status {status} | "
          f"updated {short(parse_time(thread['updatedAt'])) if thread.get('updatedAt') else '?'}")
    wanted = range(max(args.from_run, 1), (args.to_run or thread.get("runCount") or 0) + 1)
    missing = [n for n in wanted if n not in runs]
    if missing:
        print(f"# no messages returned for runs {', '.join(map(str, missing[:20]))}"
              + (" …" if len(missing) > 20 else "") + f" (fetched up to {args.max} messages)")
    last = max(runs, default=0)
    for ordinal in sorted(runs):
        entry = runs[ordinal]
        for role, text in entry["asks"]:
            print(f"[run {ordinal}] {'user' if role == 'user' else 'trigger'}: {clip(text, args.chars)}")
        if not entry["asks"]:
            print(f"[run {ordinal}] trigger: automatic (no message, such as a finished background task)")
        unfinished = ordinal == last and status in ("running", "starting", "queued", "waiting")
        if args.all_assistant or unfinished:
            for text in entry["progress"]:
                print(f"[run {ordinal}] progress: {clip(text, args.chars)}")
        if entry["final"]:
            label = "latest (run not finished)" if unfinished else "result"
            print(f"[run {ordinal}] {label}: {clip(entry['final'], args.chars)}")


# ---------- digest cache ----------

def cache_file(env, thread):
    return CACHE / safe_name(env) / f"{safe_name(thread)}.json"


def cmd_cache_get(args):
    for thread in args.thread:
        data = read_json(cache_file(args.env, thread), None)
        if not data:
            print(f"{thread} | none cached")
            continue
        runs = data.get("runs", {})
        numbers = ", ".join(str(n) for n in sorted(map(int, runs)))
        print(f"{thread} | {clip(data.get('title', ''), 60)} | cached runs {numbers or 'none'}")
        since = parse_time(args.since) if args.since else None
        until = parse_time(args.until) if args.until else None
        for ordinal in sorted(runs, key=int):
            run = runs[ordinal]
            at = parse_time(run["at"]) if run.get("at") else None
            if at and ((since and at < since) or (until and at > until)):
                continue
            stamp = short(at) if at else "?"
            print(f"  run {ordinal} ({stamp}): {run['text']}")


def cmd_cache_put(args):
    count = 0
    for line in sys.stdin.read().splitlines():
        if not line.strip():
            continue
        try:
            item = json.loads(line)
            env, thread, ordinal, text = item["env"], item["thread"], int(item["run"]), item["text"]
        except (json.JSONDecodeError, KeyError, ValueError) as error:
            fail(f"bad cache line ({error}): {clip(line, 120)}")
        path = cache_file(env, thread)
        data = read_json(path, {"runs": {}})
        for key in ("title", "project", "repo"):
            if item.get(key):
                data[key] = item[key]
        data["runs"][str(ordinal)] = {"at": item.get("at"), "text": text.strip()}
        write_json(path, data)
        count += 1
    print(f"cached {count} run digests")


# ---------- areas ----------

def cmd_areas(args):
    areas = read_json(AREAS, {})
    if args.action == "list":
        if not areas:
            print("no saved areas")
        for name, area in sorted(areas.items()):
            print(f"{name} | repo {area.get('repo') or '-'} | projects {', '.join(area.get('projects', [])) or '-'} "
                  f"| keywords {', '.join(area.get('keywords', [])) or '-'}"
                  + (f" | {area['note']}" if area.get("note") else ""))
    elif args.action == "add":
        if not args.name:
            fail("--name is required")
        area = areas.get(args.name.lower(), {})
        if args.repo is not None:
            area["repo"] = args.repo
        if args.projects is not None:
            area["projects"] = [p.strip() for p in args.projects.split(",") if p.strip()]
        if args.keywords is not None:
            area["keywords"] = [k.strip() for k in args.keywords.split(",") if k.strip()]
        if args.note is not None:
            area["note"] = args.note
        areas[args.name.lower()] = area
        write_json(AREAS, areas)
        print(f"saved area '{args.name.lower()}'")
    elif args.action == "remove":
        if areas.pop((args.name or "").lower(), None) is None:
            fail(f"no area named '{args.name}'")
        write_json(AREAS, areas)
        print(f"removed area '{args.name.lower()}'")


# ---------- last run ----------

def cmd_last_run(args):
    state = read_json(STATE, {})
    runs = state.setdefault("last_runs", {})
    scope = (args.scope or "everything").strip().lower()
    if args.action == "get":
        entry = runs.get(scope)
        print(f"scope=\"{scope}\" " + (f"until={entry['until']} saved={entry['saved']}" if entry else "none"))
    else:
        if not args.until:
            fail("--until is required")
        runs[scope] = {"until": iso(parse_time(args.until)), "saved": iso(local_now())}
        write_json(STATE, state)
        print(f"saved last run for \"{scope}\"")


# ---------- git and GitHub ----------

def cmd_git(args):
    repo = Path(args.repo)
    if not (repo / ".git").exists() and sh(["git", "-C", str(repo), "rev-parse", "--git-dir"]) is None:
        fail(f"not a git checkout: {repo}")
    if args.fetch:
        sh(["git", "-C", str(repo), "fetch", "--all", "--quiet", "--prune"])
    main = None
    for ref in ("origin/HEAD", "origin/main", "origin/master", "HEAD"):
        if sh(["git", "-C", str(repo), "rev-parse", "--verify", "--quiet", ref]):
            main = ref
            break
    window = [f"--since={args.since}", f"--until={args.until}", "--no-merges",
              "--date=format-local:%b %d %H:%M", "--format=%h|%ad|%s"]

    def log(*extra):
        out = sh(["git", "-C", str(repo), "log", *window, *extra]) or ""
        return [line for line in out.splitlines() if line.strip()]

    # Branches and remotes only: --all would include T3's internal checkpoint refs.
    shipped = log(main) if main else []
    other = log("--branches", "--remotes", "--not", main) if main else log("--branches", "--remotes")
    print(f"# {repo.name}: {len(shipped)} commits on {main or 'no main ref'}, {len(other)} on other branches")
    for title, lines in (("main", shipped), ("other", other)):
        for line in lines[: args.limit] if args.limit else lines:
            sha, date, subject = (line.split("|", 2) + ["", ""])[:3]
            print(f"{title} {sha} {date} {subject.strip()}")
        if args.limit and len(lines) > args.limit:
            print(f"{title} … {len(lines) - args.limit} more (raise --limit)")
    dirty = sh(["git", "-C", str(repo), "status", "--porcelain"]) or ""
    ahead = sh(["git", "-C", str(repo), "rev-list", "--count", "@{u}..HEAD"])
    notes = []
    if dirty.strip():
        notes.append(f"{len(dirty.splitlines())} uncommitted changes in this checkout")
    if ahead and ahead.strip() not in {"", "0"}:
        notes.append(f"{ahead.strip()} local commits not pushed")
    if notes:
        print("# " + "; ".join(notes))


def cmd_github(args):
    if not shutil.which("gh"):
        print("# gh not installed; skipped GitHub stats")
        return
    since = parse_time(args.since).date().isoformat()
    until = parse_time(args.until).date().isoformat()
    out = sh(["gh", "pr", "list", "--repo", args.repo, "--state", "merged", "--limit", "1000",
              "--search", f"merged:{since}..{until}", "--json", "number,title,mergedAt"])
    prs = json.loads(out) if out else None
    if prs is None:
        print(f"# {args.repo}: PR lookup failed (check gh auth); merged PRs unknown")
    else:
        # GitHub's merged: filter is by whole days; trim to the exact window.
        lo, hi = parse_time(args.since), parse_time(args.until)
        prs = [pr for pr in prs if lo <= parse_time(pr["mergedAt"]) <= hi]
        print(f"# {args.repo}: {len(prs)} PRs merged")
        for pr in prs:
            print(f"PR #{pr['number']} {pr['title'].strip()}")
    lo, hi = parse_time(args.since), parse_time(args.until)
    found, page = [], 1
    while True:
        out = sh(["gh", "api", f"repos/{args.repo}/deployments?per_page=100&page={page}"])
        if out is None:
            print("# deployments: lookup failed; deploy counts unknown")
            return
        batch = json.loads(out)
        if not batch:
            break
        for dep in batch:
            if lo <= parse_time(dep["created_at"]) <= hi:
                found.append(dep)
        if parse_time(batch[-1]["created_at"]) < lo:
            break
        page += 1
    if not found:
        print("# deployments: none recorded")
        return
    counts = {}
    for dep in found:
        env = dep.get("environment") or "unknown"
        state = "started"
        if env.lower() == "production":
            status = sh(["gh", "api", f"repos/{args.repo}/deployments/{dep['id']}/statuses?per_page=1"])
            latest = json.loads(status) if status else []
            # "inactive" means a successful deploy that a newer one replaced.
            state = {"inactive": "success"}.get(latest[0]["state"], latest[0]["state"]) if latest else "no status"
        counts[(env, state)] = counts.get((env, state), 0) + 1
    print("# deployments: " + ", ".join(f"{env} {state}={n}" for (env, state), n in sorted(counts.items())))


# ---------- reports ----------

def cmd_report_path(args):
    slug = re.sub(r"[^a-z0-9]+", "-", args.label.lower()).strip("-") or "summary"
    path = REPORTS / f"{local_now().strftime('%Y-%m-%d')}-{slug}.md"
    path.parent.mkdir(parents=True, exist_ok=True)
    print(path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)

    p = sub.add_parser("range", help="Resolve a time expression to UTC bounds")
    p.add_argument("expr", nargs="+")
    p.set_defaults(func=cmd_range)

    p = sub.add_parser("threads", help="List this machine's threads in a time range (t3 CLI)")
    p.add_argument("--since", required=True)
    p.add_argument("--until", required=True)
    p.add_argument("--project", action="append", required=True, help="Project ID or ID=Label; repeat")
    p.add_argument("--grep", action="append", help="Flag titles containing any of these words (nothing is dropped)")
    p.add_argument("--exclude", action="append", help="Thread ID to skip, such as the current thread")
    p.add_argument("--limit", type=int, default=0, help="0 shows every thread")
    p.set_defaults(func=cmd_threads)

    p = sub.add_parser("messages", help="Every request and the final result of each run, in full")
    p.add_argument("--thread", required=True)
    p.add_argument("--from-run", type=int, default=0)
    p.add_argument("--to-run", type=int, default=0, help="Last run to include; 0 means the latest")
    p.add_argument("--max", type=int, default=100000, help="Latest messages to fetch")
    p.add_argument("--chars", type=int, default=0, help="Cap per message; 0 keeps full text")
    p.add_argument("--all-assistant", action="store_true", help="Also print progress messages")
    p.set_defaults(func=cmd_messages)

    p = sub.add_parser("cache-get", help="Print cached run digests")
    p.add_argument("--env", required=True)
    p.add_argument("--thread", action="append", required=True)
    p.add_argument("--since")
    p.add_argument("--until")
    p.set_defaults(func=cmd_cache_get)

    p = sub.add_parser("cache-put", help="Store run digests from JSON lines on stdin")
    p.set_defaults(func=cmd_cache_put)

    p = sub.add_parser("areas", help="List, add, or remove saved area names")
    p.add_argument("action", choices=["list", "add", "remove"])
    p.add_argument("--name")
    p.add_argument("--repo", help="Repository key such as github.com/owner/name")
    p.add_argument("--projects", help="Comma-separated project titles")
    p.add_argument("--keywords", help="Comma-separated title or message keywords")
    p.add_argument("--note")
    p.set_defaults(func=cmd_areas)

    p = sub.add_parser("last-run", help="Get or set when a scope was last summarized")
    p.add_argument("action", choices=["get", "set"])
    p.add_argument("--scope")
    p.add_argument("--until")
    p.set_defaults(func=cmd_last_run)

    p = sub.add_parser("git", help="Compact commit list for a local checkout")
    p.add_argument("--repo", required=True)
    p.add_argument("--since", required=True)
    p.add_argument("--until", required=True)
    p.add_argument("--fetch", action="store_true", help="Fetch remotes first to see other machines' pushes")
    p.add_argument("--limit", type=int, default=0, help="0 lists every commit")
    p.set_defaults(func=cmd_git)

    p = sub.add_parser("github", help="Merged PRs and deployments via gh")
    p.add_argument("--repo", required=True, help="owner/name")
    p.add_argument("--since", required=True)
    p.add_argument("--until", required=True)
    p.set_defaults(func=cmd_github)

    p = sub.add_parser("report-path", help="Path for a saved Markdown report")
    p.add_argument("--label", required=True)
    p.set_defaults(func=cmd_report_path)

    args = parser.parse_args()
    args.func(args)


if __name__ == "__main__":
    main()
