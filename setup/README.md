# Setup and maintenance

Run the commands below from the Ystack repository root.

## Install

Use Codex or Claude Code. The installer requires Git to clone the repository and Python 3.10 or newer to run. The installer uses only Python's standard library.

```sh
git clone https://github.com/yigitefeoktar/Ystack.git
cd Ystack
python setup/install.py --dry-run
python setup/install.py
```

On Windows, use `py -3` instead of `python` if that is your Python command.

The default destination is `~/.agents/skills`, the current documented user skill directory. Each skill is installed as its own folder. The command does **not** change your global instructions, enable integrations, create projects, or grant publishing permissions.

For an existing Codex installation that uses `~/.codex/skills`, select that directory explicitly:

```sh
python setup/install.py --skills-dir ~/.codex/skills
```

Install selected skills with repeatable `--skill` options:

```sh
python setup/install.py --skill confirm-task-understanding --skill game-audio-review
```

Existing destinations are never overwritten by default. To update installed copies, review the changes first, then run the same command with `--force`. Replaced copies are backed up outside the skill discovery folder, and the installer prints their paths. Do not install the same named skills in both user directories: duplicate names can appear in selectors.

Include `--skill work-log` in a selective install to share thread logs with Thread Catch-Up, Confirm Task Understanding, or Codex QA. An established thread creates its first log when it takes up its next task. The skill stores logs in `~/.ystack/work-logs/` for the local user. Topic guides live with the project docs.

Work Summary reads threads on every reachable linked machine through T3. Install it on each machine you run it from. It keeps its saved summaries, area names, and last-run times in `~/.ystack/work-summaries/` on that machine, and copies saved areas to linked machines when it can reach them. Its helper script uses the `t3` CLI that T3 Code installs, plus `git` and, optionally, an authenticated `gh` for pull request and deployment counts.

Codex normally discovers skill changes automatically. If a skill does not appear, restart Codex and check for a disabling `[[skills.config]]` entry in your Codex configuration. Ystack does not edit that configuration. See the official [skill guide](https://learn.chatgpt.com/docs/build-skills.md).

### Personal AGENTS.md

[AGENTS.md](AGENTS.md) is the author's actual global preference file. It covers simple game UI, generated artwork, no native game scrollbars, code-rendered comparisons for small visual changes, generated concepts for major designs, and quiet URL links at the bottom of responses.

Read it before adopting it. The recommended approach is to merge the preferences you want into your existing `$CODEX_HOME/AGENTS.md` (usually `~/.codex/AGENTS.md`). They are preferences, not a universal requirement for every developer.

If you want the complete file instead, the installer can copy it explicitly:

```sh
python setup/install.py --agents
```

An existing global file causes a preflight error unless you also pass `--force`; that creates a backup before replacement. `--codex-home PATH` selects a different destination, otherwise `CODEX_HOME` or `~/.codex` is used. Global `AGENTS.override.md`, if present, can take precedence. See the official [AGENTS.md guide](https://learn.chatgpt.com/docs/agent-configuration/agents-md.md).

For Dot handoffs, put the recipient address in a private `DOT.md` beside the installed `AGENTS.md` on each machine that needs it. Keep that file outside the repository and connect an email account in the agent session.

## T3 Code, Codex, and Claude Code

See [T3_SETUP.md](T3_SETUP.md) for the shared setup and T3 workflows. The [Claude adapter](CLAUDE.md) assumes the default sibling `.claude` and `.codex` homes. Preserve existing Claude instructions and adjust the import for a custom Codex home. Install the published skills in Claude's personal skills directory or link them to the canonical Codex copies. Check existing linked folders before replacing them.

`--agents` installs AGENTS.md and its two companion guides, [T3_SETUP.md](T3_SETUP.md) and [YSTACK_MAINTENANCE.md](YSTACK_MAINTENANCE.md). Existing files are backed up with `--force`. It does not overwrite your Claude adapter or install Claude junctions. For Claude-only use, adapt the import to the location of your shared instructions and keep the companion guides alongside them. Invocation syntax and available tools depend on the provider/host; explicit-only manager behavior must also be respected when a host does not enforce Codex YAML metadata.

The host guide covers T3 project/thread tools, provider-aware delegation, workspace isolation, inline HTML visuals, shared-browser use, PR linking/watching, and secret handling. It does not grant permission to create chats or activate manager mode merely by installation.

## Add a Windows machine

Ystack supplies the shared instructions and skills. Each machine runs its own T3 host, providers, and project tools. The user-facing T3 label can follow the fleet naming convention, for example `Laptop (Gold)`. Use a hostname such as `laptop-gold` in Windows.

1. Install [T3 Code](https://t3.codes/docs/install), Git, and Python 3.10 or newer on the new host. Install any project runtimes there as needed. Set up [Codex](https://t3.codes/docs/providers-codex) and [Claude Code](https://t3.codes/docs/providers-claude) in **Settings → Providers** and sign in there. Configure the Git author on the new host and verify T3 can make a local commit in a disposable repository.
2. If the desktop app should open at Windows sign-in, place a shortcut to the installed T3 desktop executable in the current user's Windows Startup folder. Use the [T3 background service](https://t3.codes/docs/background-service) if the host needs to stay reachable with the desktop window closed. At the next normal sign-in, check the app or service is running and can still find Git.
3. Clone Ystack, then use the same Codex skill location and shared instructions as the other Windows hosts. On a clean install with the default Codex and Claude homes, run the following from the repository root. Check the dry run before installing. On an existing machine, compare conflicts and use a reviewed backup or merge for any local modifications.

   ```powershell
   python setup/install.py --skills-dir "$HOME/.codex/skills" --agents --dry-run
   python setup/install.py --skills-dir "$HOME/.codex/skills" --agents
   ```

4. If the new host has no `~/.claude/CLAUDE.md`, copy [the adapter](CLAUDE.md) there. With an existing file, preserve its contents and add the `@../.codex/AGENTS.md` import once. Adjust the import for custom home locations. Link the installed Ystack skills from Claude's skill directory to the same files Codex reads.

   ```powershell
   .\setup\link-claude.ps1 -WhatIf
   .\setup\link-claude.ps1
   ```

   The helper makes missing junctions and keeps correct existing ones. It stops on a different destination path so you can review the conflict. For custom homes, use `-CodexHome` and `-ClaudeHome`.

5. Apply the [conversation and session retention settings](T3_SETUP.md#keep-conversation-and-session-history) to the T3 environment and each provider home. Verify the effective settings before using or migrating existing conversations.
6. Install any required plugins, local MCP dependencies, and account connections on the new host. Keep credentials, account state, private endpoint values, and project `.env` files in local configuration. Choose the same project repository on both hosts for Git work.
7. [Link the environments in T3](https://t3.codes/docs/remote-access#link-another-environment). Choose a reverse link too if threads need to move in both directions. In fresh sessions, verify both providers see a shared skill. For an end-to-end handoff check, move an idle disposable thread with an unpublished commit, an uncommitted edit, and a new file. Confirm the move in the originating thread and verify the conversation and Git changes on arrival. For new work, start directly on the host that should run it. [T3 handoff procedure](https://t3.codes/docs/remote-access#continue-a-thread-on-another-machine)

### Refresh an existing machine

Run `git pull --ff-only` from the local Ystack checkout. Use `--skill NAME` for each skill you want to install or refresh. If those destinations or the shared guides already exist, review their differences and use `--force --dry-run` before a selective `--force` update. Keep machine-specific references such as a private deployment configuration on their own host. Run the junction helper again after installing a new skill and verify it in a fresh session. New public skills require explicit approval under the [maintenance guide](YSTACK_MAINTENANCE.md).

## Try it

```text
Catch me up on this thread. What needs me first?
```

```text
Use $work-summary to summarize what we did on the help menu since November 19.
```

```text
Use $work-log to park the AI setup menu until playtesting and keep it on the open items list.
```

```text
Use $confirm-task-understanding to check this plan before implementing it: ...
```

```text
Use $game-audio-review to review this game's existing sounds and open the
preview page. Leave the gameplay sounds unchanged.
```

```text
Connect this game to ByteBrew. Keep analytics observer-only.
```

```text
Put this game on Crazy Games. Prepare the Basic Launch draft for my review.
```

```text
Use $master-project-manager to make this chat the manager of this project.
Reuse and message its implementation chats, and create new implementation
chats as needed.
```

The final example is a deliberate project-scoped delegation grant. Installing Ystack or discussing the manager skill does not activate the manager or provide that grant.

## Adapt it to your environment

These skills come from a real personal setup. **Games Hub still names the author's public repository and site. Configure your own hub before using it for publication.** The deployment skill also contains historical project references, Windows-specific backend conventions, and a preference for free services. These are not evidence that your accounts or machine have the same setup.

Read [customization](customization.md) for project bindings, integration requirements, activation behavior, update/restore instructions, and limitations. The public PC reference omits personal machine endpoints and assigned ports; no credentials or runtime manager notes are included. The other skill files are snapshots of the installed collection; Master Project Manager is included without a workflow redesign.

## Skill launcher

The [skill launcher](https://yigitefeoktar.github.io/Ystack/) is rebuilt on GitHub Pages from the `skills/*/SKILL.md` files on `main`. It lists the published catalog. T3 Code's picker shows which of those skills your current provider has installed and enabled. Open the launcher in a browser or add it to your iPhone Home Screen from Safari's Share menu.

Paste the copied `$skill-name` into T3 Code and select the matching skill from its picker before sending. If the picker does not open on paste, type `$` in the composer to open it. See [T3 Code's composer guide](https://t3.codes/docs/composer#commands-and-skills).

To build a local copy, install the development requirements and run `python setup/build_launcher.py`. Open the generated `out/skill-launcher/index.html`. For local browser testing, you can serve that directory with `python -m http.server --bind 127.0.0.1 --directory out/skill-launcher`.

## Development

```sh
python -m pip install -r setup/requirements-dev.txt
python setup/validate.py
python -m unittest discover -s setup/tests -v
```

The installer itself needs no third-party dependencies. Validation uses PyYAML. These checks validate packaging and installation, not a live deployment, ByteBrew ingestion, audio playback, or CrazyGames acceptance.

When changing a skill, keep its activation description accurate and update its supporting files and examples together. Test consequential behavior in an isolated workspace; do not use someone else's live project just to test routing. Contributions should preserve the distinction between user intent, tool access, and permission for external actions.

See the [maintenance guide](YSTACK_MAINTENANCE.md) for syncing changes to Ystack.
