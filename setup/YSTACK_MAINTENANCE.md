# Ystack maintenance

This guide applies when maintaining Yigit Efe Oktar's shared Codex and Claude Code instructions or adding or updating a personal skill in [Ystack](https://github.com/yigitefeoktar/Ystack). The procedure works from the dedicated maintenance chat or any regular chat where Yigit asks for an edit. For the shared files and provider setup, see [T3_SETUP.md](T3_SETUP.md).

## Approve new skills before publishing

Get Yigit's explicit approval before first publishing any skill to Ystack. This includes skills already installed on his machines and skills first shared through a public pull request. For a batch, name every skill, summarize what will become public, and mention any local details that will be omitted. A direct request to publish those named skills supplies approval for that batch. Keep the drafts local while approval is pending. Standing authorization covers updates to published skills.

## Sync approved changes

1. Identify the canonical installed file and its matching public copy. Shared instruction files are under `setup/` in Ystack. Published skills are under `skills/`. Codex and Claude Code share those sources, so edit each canonical source once. Verify the Ystack checkout and its Git remote before publishing.
2. Update the matching Ystack files and any affected usage documentation in the same task. Preserve public redactions and portability notes. Keep credentials, private endpoints, runtime state, and unrelated system, plugin, or disabled skills out of the public repository.
3. For a new skill, include its references and scripts, add it to the README and validator, and review the whole package for machine-specific values and credentials. Keep reusable instructions public and configure live values on each machine.
4. Run the relevant validation described in the repository setup guide. Review the diff, preserve unrelated work, and safely reconcile newer remote changes. Use the explicit approval for new skills and Yigit's standing authorization for updates to existing published files when committing and pushing task changes to `main`.
5. Verify the published commit. Install the approved updates on the machines that need them using the onboarding guide. Preserve local edits and identify any offline machine or pending sync in the report.

For adopters, keep personal changes local or point your maintenance instructions at your own fork. Yigit's standing authorization applies only to his setup.
