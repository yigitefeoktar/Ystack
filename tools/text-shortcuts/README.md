# Text Shortcuts for Windows

Text Shortcuts edits the text selected in a supported Windows editor. It runs from the system tray and shows progress inside the focused field when the editor exposes its location.

## Install on Windows

Use Windows 10 or 11 x64 with .NET Framework 4.8 or later. You need an eligible ChatGPT Plus or Pro account with access to GPT-6 Luna. Each user signs in with their own account and grants permission in the browser. The bundled ChatGPT sign-in integration is licensed for noncommercial use. [Sign in with ChatGPT](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt)

1. Download `Text-Shortcuts-Windows-x64.zip` and `SHA256SUMS.txt` from the [Windows release](https://github.com/yigitefeoktar/Ystack/releases/tag/text-shortcuts-v0.1.0).
2. In PowerShell, run `Get-FileHash .\Text-Shortcuts-Windows-x64.zip -Algorithm SHA256` from the download folder. Compare the hash with `SHA256SUMS.txt`. The executable is unsigned. You can also build it from the source below.
3. Extract the entire ZIP to a folder you intend to keep. Open `Text Shortcuts.exe` inside the extracted folder. The ZIP includes the Node.js runtime and the files the app needs.
4. In **Settings**, choose **Continue with ChatGPT**. Sign in through the browser and approve ChatGPT plan usage. Back in Settings, confirm that plan usage is enabled and GPT-6 Luna is available. You can reopen **Settings** from the system tray icon.
5. In a spare text field, type `This are a test.` and press **Win + Shift + G**. Release the keys and wait for the correction. Use the editor's Undo to revert it. For part of a longer field, highlight the passage before pressing a shortcut.
6. To open Text Shortcuts at future sign-ins, tick **Start automatically with Windows** in Settings.

The progress message is visual only and disappears when the edit succeeds. Press **Esc** before replacement to cancel the edit. If the text needs no changes or an edit fails, the app briefly shows the result in the field when it fits. Other errors appear as tray notifications.

All three modes preserve the original spaces, tabs, and blank lines at the start of the text they edit.

| Shortcut | Action |
| --- | --- |
| Win + Shift + G | Improve grammar, wording, and structure within each sentence, preserving sentence boundaries, sentence order, intent, and deliberate wording. |
| Win + Shift + P | Rewrite and organize a prompt so another AI can follow it, combining, splitting, or reordering sentences when helpful while preserving the scope and every distinct detail. |
| Win + Shift + T | Translate non-English passages into English and preserve existing English. |

In both Grammar fix and Prompt Rewrite, put a non-English word or phrase inside curly double quotation marks (“…”), and it will be translated into English using the surrounding context. These quotation marks are translation markers and are removed. The app then performs the mode's normal edits on the whole writing, including the translated text. For example, `I needs a “çekiç” for fix the chair.` becomes `I need a hammer to fix the chair.` Grammar fix can reorder words or clauses within each sentence; Prompt Rewrite can also combine, split, or reorder sentences. Other quotation marks, names, URLs, code, file paths, technical identifiers, and numerical values are preserved.

While Text Shortcuts runs, it captures exactly Win + Shift + G/P/T before Windows handles them. Release the keys to start the edit. Extra Ctrl or Alt modifiers and other shortcuts keep their normal behavior. Exit Text Shortcuts to restore the original Win + Shift combinations.
The shortcut listener runs on its own Windows message loop so it can respond while the tray app is busy.

Windows features remain available: use Win + P for display projection, or Win + T followed by Left/Right to navigate the taskbar. No Windows-wide shortcut settings are changed.

The Settings window shows whether your ChatGPT connection permits plan usage and lists the app's model. The app requests GPT-6 Luna with Low reasoning when the connected account exposes Luna. **Manage usage** opens ChatGPT's usage page. **Start automatically with Windows** is optional. Use **Exit** in the tray menu before moving the folder. To remove the portable app, disconnect the account, turn off Windows startup if enabled, exit from the tray, and remove the extracted folder.

## Troubleshoot and update

- If a shortcut does nothing, check that Text Shortcuts is running in the system tray. Start `Text Shortcuts.exe` from its extracted folder if it is closed.
- If Settings asks you to reconnect, choose **Reconnect ChatGPT** and confirm that your account grants plan usage. Use **Manage usage** to check usage limits.
- If a field is too long or has inline objects, highlight a shorter passage of plain text. If the app offers **View last result** in the tray menu, you can use that result to make the edit manually.
- To update, choose **Exit** from the tray menu, then extract the newer ZIP over the full app folder. Reopen `Text Shortcuts.exe`. Keeping the folder path the same preserves the target of the optional sign-in task.

## Speed and recovery

The ChatGPT account worker starts in the background with the app and checks the existing connection and model availability without generating text. The first shortcut waits for that setup if it is still running. On a supported paste editor, the app restores your clipboard as soon as it observes the full expected replacement. Editors that cannot confirm it retain the previous compatibility wait. Network and model response time still vary; the app continues to use GPT-6 Luna with Low reasoning.

A small background supervisor restarts the tray app if it crashes or stops sending its UI heartbeat for about 20 seconds. Recovery starts after a short delay; repeated failures use increasing delays up to 30 seconds. It never replays an interrupted edit. If an edit was interrupted, check the field and invoke the shortcut again after recovery. A crash during clipboard staging can still prevent restoration of the previous clipboard.

Choosing **Exit** deliberately stops the app and its supervisor. Windows sign-out also stops recovery. When **Start automatically with Windows** is enabled, a per-user Windows scheduled task launches the app shortly after you sign in, including on battery power. The app migrates its old Startup folder shortcut or registry entry when it next opens. To stop a supervised instance before updating its files, run `Text Shortcuts.exe --stop` and wait for both instances to exit. Two processes with the same executable name are normal while recovery is active: one supervisor and one tray app.

## Editor compatibility

- The focused control must expose a writable selection through Windows UI Automation. The whole field or the highlighted passage can contain up to 16,000 characters. Password fields, elevated editors, and controls that hide their selections may be unavailable.
- The shortcut selects the text around the cursor up to an inline screenshot or a T3 Code citation, skill, file, folder, file mention, or code block. It leaves citations and their comments intact. In a formatted T3 Code draft, an automatic edit may select only the current paragraph to preserve surrounding formatting. To edit across several text sections, invoke the shortcut in each section or highlight the passage you want to edit, leaving inline items outside the selection.
- The utility verifies the selected range and its surrounding text again before replacing it. Typing, clicking, or switching windows while waiting can cancel the edit.
- Windows native edit controls can accept a direct replacement. Other supported editors use one plain text paste. Paragraphs and line breaks can be carried through as text. The editor decides how styles apply to inserted text.
- If a paste is needed, the utility temporarily stages the result and restores the clipboard, including common image formats, rich text, and copied file lists. It leaves a newer copy alone. Some virtual files and embedded objects can prevent a safe backup.
- Screenshot clipboard providers can advertise a format before its data is ready. The app retries a failed read with the clipboard lock released, up to three complete snapshots. When a backup is unavailable, a supported Chromium editor can receive a short single-line result through Windows text input. If the edit cannot be applied or confirmed, select **View last result** from the Text Shortcuts tray menu. These fallbacks leave the clipboard intact until you choose to copy the result.
- The selected text goes to OpenAI only when a shortcut is invoked. The utility keeps no edit history. ChatGPT credentials are encrypted with Windows DPAPI for the current user. Requests set `store: false`.

## Build from source

Clone Ystack and open PowerShell in `tools\text-shortcuts`. Use Windows x64 with .NET Framework 4.8 or later and the official Windows x64 Node.js ZIP for version 22 or later. Extract Node.js and put that folder on your `PATH` so `node.exe` and `npm.cmd` are available. Keep the Node.js `LICENSE` beside `node.exe` so the build can include it.

```powershell
.\build.ps1
```

Run `dist\Text Shortcuts.exe`. The build copies the installed Node executable and its matching license. The source bundle includes the fallback license for Node v26.13.0, the version used in the portable ZIP.

Before installing a new build, run `tests\verify-release.ps1` on an idle Windows desktop. It checks the shortcut listener, the full edit in a standalone editor, Undo, cancellation, and process recovery.

The ChatGPT worker uses the official Sign in with ChatGPT DevKit at commit `0a36fefeb913055c8c7a1a29b63d82b96b2e841a`. The local extension adds the optional Low reasoning parameter to the DevKit's streamed response call. [OpenAI integration guide](https://developers.openai.com/cookbook/articles/sign-in-with-chatgpt) · [GPT-6 Luna model documentation](https://developers.openai.com/api/docs/models/gpt-6-luna)

Run `node tests/auth-wire.mjs` after building to verify the request fields and response completion handling with a simulated endpoint. Run `node tests/account-smoke.mjs` to check Windows credential encryption and sign-in initiation using a temporary profile. Compile Windows checks with `tests\build-smoke.ps1`. `WindowsSmoke.exe` uses a synthetic editor on an idle interactive desktop and sends keyboard input to that fixture. `ClipboardSmoke.exe` requires a separate Windows clipboard station and skips if Windows cannot provide one.

`ShortcutSmoke.exe` checks exact shortcut matching, repeats, key-release order, unaffected Win + P/Win + T combinations, and hook installation. For the stateful rich-editor regression, run `node tests/rich-editor-fixture.mjs`, open its localhost URL in a visible Chromium editor with accessibility enabled, focus its synthetic field, and run `RichEditorSmoke.exe http://127.0.0.1:PORT`. The fixture keeps a separate paste selection to reproduce accessibility selection inserting before the draft. Its expected result replaces the whole draft.

`RecoverySmoke.exe` uses isolated synthetic child processes to check crash recovery, heartbeat failure, and intentional shutdown. `AuthWarmSmoke.exe` uses a fake local worker to check first-edit ordering and cancellation while warming the connection. These checks do not use your ChatGPT account.

## Licenses

The original Text Shortcuts code and documentation are covered by the [MIT License](LICENSE). The OpenAI DevKit in `auth/vendor`, its modifications, and the compiled DevKit in `auth/devkit` are covered by the Sign-In with ChatGPT DevKit Noncommercial License v1.0. Use the bundled DevKit for personal learning, experimentation, or development within the license terms. Commercial use requires a separate written agreement with OpenAI. The license and notices are in `auth/vendor` in the source and `auth/devkit` in the portable ZIP. [OpenAI DevKit license](https://github.com/openai/sign-in-with-chatgpt-devkit/blob/0a36fefeb913055c8c7a1a29b63d82b96b2e841a/LICENSE)

The bundled Node.js runtime and npm dependencies have their own licenses. The archive includes the Node.js license and the licenses shipped with its npm packages.
