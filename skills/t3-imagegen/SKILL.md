---
name: t3-imagegen
description: Generate or edit raster images from Claude Code in T3 Code by delegating to Codex ImageGen. Use when the user requests that handoff or asks Claude for a generated bitmap and direct image generation is unavailable. Use normal project tools for code-rendered previews and vector assets.
---

# T3 ImageGen

Claude handles the request. Codex produces the image. Keep the handoff to the asset brief, absolute reference paths with their roles, transparency when requested, and a writable absolute output path in the shared workspace. Default to one image and a new filename.

1. Use the live T3 orchestration tools. Run `orchestrator_capabilities` once per thread before the first `delegate_task` and reuse its results. Select an available Codex provider instance with `gpt-6.2-sol` and `target.options.reasoningEffort: low`. If that target or setting is unavailable, report it. Do not silently switch models or providers.
2. Use one `delegate_task` with the shared checkout and `mode: wait` when the result is needed in this turn. Give the child only this task: “Use built-in ImageGen for the brief below. Generate only the requested output. Save a valid PNG at the specified path using the tool result, and return only the absolute file path, or a short explanation if blocked. Limit file access to the given inputs, image output, and built-in image workflow. Leave project code alone and do not delegate.” Append the brief, references and destination. Never send secrets or the surrounding conversation.
3. Follow the tool's returned `next`. If the wait times out and T3 will resume the parent on completion, return control to T3 without polling or launching a replacement. Success requires a readable nonempty PNG at the agreed path. Present it or use it for the requested task. If built-in ImageGen or the file handoff is unavailable, report the specific blocker. Do not substitute an API key, another renderer, or a placeholder image.

In a Codex session with built-in ImageGen already available, use it directly for image work. An image-only child never invokes this skill to delegate again.
