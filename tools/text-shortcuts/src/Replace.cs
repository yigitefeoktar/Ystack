using System;
using System.Drawing;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Threading.Tasks;

internal static class Replace
{
    internal static async Task<bool> RunAsync(IntPtr window, Native.Target target, Func<string, CancellationToken, Task<string>> transform,
        Action<Rectangle, Func<bool>> showProgress = null)
    {
        using (var guard = new Native.InputGuard(target))
        {
            try { return await RunGuardedAsync(window, target, guard, transform, showProgress); }
            catch (EditError)
            {
                if (guard.Escape.IsCompleted) throw new OperationCanceledException();
                throw;
            }
        }
    }

    private static async Task<bool> RunGuardedAsync(IntPtr window, Native.Target target, Native.InputGuard guard,
        Func<string, CancellationToken, Task<string>> transform, Action<Rectangle, Func<bool>> showProgress)
    {
        for (var attempt = 0; guard.Current && Native.ModifiersDown() && attempt < 40; attempt++)
            await Task.Delay(25);
        if (!guard.Current || Native.ModifiersDown()) throw Selection.Changed();

        var original = await Selection.ReadForEditAsync(target, () => guard.Current, guard.SelectAll, guard.SyncSelection);
        if (!guard.Current) throw Selection.Changed();
        if (showProgress != null) showProgress(original.FieldBounds, () => guard.Current);
        var result = await TransformAsync(original.Text, guard.Escape, transform);
        if (!guard.Current) throw Selection.Changed();
        result = PreserveLeadingWhitespace(original.Text, result);
        if (result == original.Text) return false;
        if (String.IsNullOrWhiteSpace(result) || result.Length > 48000 || result.IndexOf('\0') >= 0)
            throw new EditError("The result was empty or could not be pasted safely.");

        var current = await Selection.ReadAsync(target, true);
        if (!guard.Current || !original.SameAs(current)) throw Selection.Changed();

        if (Native.SupportsNativeReplace(target))
        {
            guard.BeginReplacement();
            Native.ReplaceNative(target, result);
            await CheckEffect(target, original, guard);
            return true;
        }

        ClipboardLease clipboard = null;
        string clipboardError = null;
        try { clipboard = await ClipboardLease.StageAsync(window, result, () => guard.Current); }
        catch (ClipboardUnavailable error) { clipboardError = error.Message; }
        if (clipboard == null)
            return await ApplyWithoutClipboardAsync(target, original, result, clipboardError, guard);

        ExceptionDispatchInfo failure = null;
        try
        {
            // Recheck after clipboard acquisition, which may have waited on another app.
            await VerifySelectionAsync(target, original, guard);
            guard.BeginReplacement();
            guard.Paste(clipboard);
            await WaitForPasteAsync(target, original, result, guard);
            if (!guard.AllowedPaste) throw Selection.Changed();
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }
        await clipboard.RestoreAsync();
        if (failure != null) failure.Throw();
        await CheckEffect(target, original, guard);
        return true;
    }

    internal static string PreserveLeadingWhitespace(string original, string result)
    {
        var prefixLength = 0;
        while (prefixLength < original.Length && Char.IsWhiteSpace(original[prefixLength]))
            prefixLength++;
        if (prefixLength == 0 || result == null) return result;

        return original.Substring(0, prefixLength) + result.TrimStart();
    }

    private static async Task<bool> ApplyWithoutClipboardAsync(Native.Target target, Selection original, string result,
        string clipboardError, Native.InputGuard guard)
    {
        if (!guard.Current) throw Selection.Changed();
        if (!Native.SupportsLiteralTyping(target, result))
            throw new ManualEditResult(result, clipboardError + " Your draft is unchanged. Use the result below to update it.");

        await VerifySelectionAsync(target, original, guard);
        guard.BeginReplacement();
        if (guard.TypeLiteral(result))
        {
            // SendInput queues the characters. Chromium can take multiple
            // seconds to insert them, especially in a rich text composer.
            var elapsed = System.Diagnostics.Stopwatch.StartNew();
            var timeout = Math.Max(1500, result.Length * 6);
            while (guard.Current && elapsed.ElapsedMilliseconds < timeout)
            {
                await Task.Delay(100);
                if (!guard.Current) break;
                try
                {
                    var current = await Selection.ReadAsync(target, false);
                    if (guard.Current && original.MatchesReplacement(current, result)) return true;
                }
                catch (EditError) { /* The editor can briefly report no selection while processing input. */ }
            }
        }
        throw new ManualEditResult(result, "Check your draft. Text Shortcuts could not verify the full replacement.");
    }

    private static async Task VerifySelectionAsync(Native.Target target, Selection original, Native.InputGuard guard)
    {
        var current = await Selection.ReadAsync(target, true);
        if (!guard.Current || !original.SameAs(current)) throw Selection.Changed();
        if (!original.AutomaticallySelected) return;

        // Reassert a whole-field selection through the editor's keyboard path.
        guard.SelectAll();
        for (var attempt = 0; attempt < 8; attempt++)
        {
            await Task.Delay(25);
            current = await Selection.ReadAsync(target, false);
            if (!guard.Current) throw Selection.Changed();
            if (original.SameAs(current)) return;
        }
        throw Selection.Changed();
    }

    private static async Task WaitForPasteAsync(Native.Target target, Selection original, string result, Native.InputGuard guard)
    {
        var elapsed = System.Diagnostics.Stopwatch.StartNew();
        while (elapsed.ElapsedMilliseconds < 650)
        {
            await Task.Delay(25);
            if (!guard.Current) break;
            if (!guard.AllowedPaste) continue;
            try
            {
                var current = await Selection.ReadAsync(target, false);
                // Observing the entire expected field proves the editor read
                // this paste. It is then safe to restore the original clipboard.
                if (original.MatchesReplacement(current, result)) return;
            }
            catch (EditError) { break; } // Retain the compatibility wait below.
        }
        var remaining = 650 - (int)elapsed.ElapsedMilliseconds;
        if (remaining > 0) await Task.Delay(remaining);
    }

    private static async Task<string> TransformAsync(string text, Task escape, Func<string, CancellationToken, Task<string>> transform)
    {
        if (escape.IsCompleted) throw new OperationCanceledException();
        using (var cancellation = new CancellationTokenSource())
        {
            var request = transform(text, cancellation.Token);
            await Task.WhenAny(request, escape);
            if (escape.IsCompleted) cancellation.Cancel();
            try
            {
                var result = await request;
                cancellation.Token.ThrowIfCancellationRequested();
                return result;
            }
            catch (Exception)
            {
                cancellation.Token.ThrowIfCancellationRequested();
                throw;
            }
        }
    }

    private static async Task CheckEffect(Native.Target target, Selection original, Native.InputGuard guard)
    {
        if (guard.Current)
        {
            Selection current;
            try { current = await Selection.ReadAsync(target, false); }
            catch (EditError) { return; } // Some editors close or replace their control on paste.
            if (guard.Current)
            {
                if (original.SameAs(current))
                    throw new EditError("The editor did not accept the paste.");
            }
        }
    }
}

internal sealed class ManualEditResult : EditError
{
    internal readonly string Text;
    internal ManualEditResult(string text, string message) : base(message) { Text = text; }
}
