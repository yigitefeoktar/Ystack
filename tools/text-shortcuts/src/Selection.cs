using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Automation.Text;

internal sealed class Selection
{
    private const int SelectionLimit = 16000;
    private const int ContextLimit = 250000;
    private readonly AutomationElement editor;
    internal readonly string Before, Text, After;
    internal readonly Rectangle FieldBounds;
    internal readonly bool AutomaticallySelected;

    private Selection(AutomationElement editor, string before, string text, string after, Rectangle fieldBounds, bool automaticallySelected)
    {
        this.editor = editor;
        Before = before;
        Text = text;
        After = after;
        FieldBounds = fieldBounds;
        AutomaticallySelected = automaticallySelected;
    }

    internal bool SameAs(Selection other)
    {
        return editor.Equals(other.editor) && Before == other.Before && Text == other.Text && After == other.After;
    }

    internal bool MatchesReplacement(Selection other, string replacement)
    {
        return editor.Equals(other.editor) &&
            ReplacementTextMatches(Before + Text + After, Before + replacement + After,
                other.Before + other.Text + other.After);
    }

    internal static bool ReplacementTextMatches(string original, string expected, string actual)
    {
        var normalized = NormalizeLineBreaks(expected);
        // For edits that change only trailing line breaks, an unchanged editor
        // can look equivalent. Keep the compatibility wait for those edits.
        return NormalizeLineBreaks(original) != normalized && NormalizeLineBreaks(actual) == normalized;
    }

    internal static Task<Selection> ReadAsync(Native.Target target, bool requireSelection)
    {
        return Task.Run(() => Read(target, requireSelection, null, null));
    }

    internal static Task<Selection> ReadForEditAsync(Native.Target target, Func<bool> safe, Action keyboardSelectAll = null,
        Action syncSelection = null)
    {
        return Task.Run(() => Read(target, true, safe, keyboardSelectAll, syncSelection));
    }

    private static Selection Read(Native.Target target, bool requireSelection, Func<bool> selectAllWhenSafe,
        Action keyboardSelectAll, Action syncSelection = null)
    {
        if (!target.Equals(Native.Target.Current())) throw Changed();
        try
        {
            var focused = AutomationElement.FocusedElement;
            if (focused == null || !focused.Current.HasKeyboardFocus || !focused.Current.IsEnabled || focused.Current.IsPassword)
                throw Unsupported();
            if (!target.OwnsEditorProcess(focused.Current.ProcessId))
                throw Unsupported();
            var kind = focused.Current.ControlType;
            if (kind != ControlType.Edit && kind != ControlType.Document)
                throw Unsupported();

            object pattern;
            if (!focused.TryGetCurrentPattern(TextPattern.Pattern, out pattern)) throw Unsupported();
            var document = (TextPattern)pattern;
            object value;
            if (focused.TryGetCurrentPattern(ValuePattern.Pattern, out value) && ((ValuePattern)value).Current.IsReadOnly)
                throw Unsupported();
            var ranges = document.GetSelection();
            if (ranges == null || ranges.Length != 1) throw new EditError("Select one continuous range of text.");
            var range = ranges[0];
            var writableEdit = kind == ControlType.Edit && value is ValuePattern;
            var inlineObjects = requireSelection ? FindInlineObjects(focused) : new AutomationElement[0];
            var automaticallySelected = false;
            if (selectAllWhenSafe != null &&
                range.CompareEndpoints(TextPatternRangeEndpoint.Start, range, TextPatternRangeEndpoint.End) == 0)
            {
                var whole = document.DocumentRange;
                string precedingLabel, followingLabel;
                var textRange = GetTextRegion(document, whole, range, focused, inlineObjects, out precedingLabel, out followingLabel);
                if (textRange.Compare(whole))
                {
                    range = SelectAll(document, range, focused, writableEdit, selectAllWhenSafe, keyboardSelectAll);
                    automaticallySelected = true;
                }
                else
                {
                    range = SelectTextRegion(document, textRange, range, focused, writableEdit, selectAllWhenSafe,
                        syncSelection, inlineObjects, precedingLabel, followingLabel);
                }
            }

            var text = range.GetText(SelectionLimit + 1);
            if (requireSelection && (text.IndexOf('\ufffc') >= 0 || ContainsInlineObject(document, range, inlineObjects)))
                throw AttachmentSelection();
            if (!Equals(range.GetAttributeValue(TextPattern.IsReadOnlyAttribute), false) && !writableEdit)
                throw Unsupported();
            if (requireSelection && String.IsNullOrWhiteSpace(text))
                throw new EditError("Select some editable text first.");
            if (text.Length > SelectionLimit || text.IndexOf('\0') >= 0)
                throw new EditError("Select up to 16,000 characters of text.");

            // Capture both sides, not just the selected text. This distinguishes
            // two identical selections at different positions in the same field.
            var before = document.DocumentRange;
            before.MoveEndpointByRange(TextPatternRangeEndpoint.End, range, TextPatternRangeEndpoint.Start);
            var after = document.DocumentRange;
            after.MoveEndpointByRange(TextPatternRangeEndpoint.Start, range, TextPatternRangeEndpoint.End);
            var prefix = before.GetText(ContextLimit + 1);
            var suffix = after.GetText(ContextLimit + 1);
            if (prefix.Length + suffix.Length > ContextLimit)
                throw new EditError("This editor contains too much text to verify the selection safely.");
            if (!target.Equals(Native.Target.Current())) throw Changed();
            var fieldBounds = selectAllWhenSafe == null ? Rectangle.Empty : GetFieldBounds(focused);
            return new Selection(focused, prefix, text, suffix, fieldBounds, automaticallySelected);
        }
        catch (ElementNotAvailableException) { throw Changed(); }
        catch (System.Runtime.InteropServices.COMException) { throw Unsupported(); }
        catch (InvalidOperationException) { throw Unsupported(); }
    }

    private static bool Overlaps(TextPatternRange range, TextPatternRange other)
    {
        return range.CompareEndpoints(TextPatternRangeEndpoint.Start, other, TextPatternRangeEndpoint.End) < 0 &&
            range.CompareEndpoints(TextPatternRangeEndpoint.End, other, TextPatternRangeEndpoint.Start) > 0;
    }

    private static AutomationElement[] FindInlineObjects(AutomationElement editor)
    {
        // T3 Code exposes its inline chips through accessibility controls
        // even when the editor's text has no object replacement character.
        return editor.FindAll(TreeScope.Descendants,
            new OrCondition(
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Hyperlink),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.ComboBox)))
            .Cast<AutomationElement>()
            .Select(InlineObject)
            .Where(element => element != null)
            .ToArray();
    }

    private static AutomationElement InlineObject(AutomationElement element)
    {
        var name = element.Current.Name ?? "";
        if (element.Current.ControlType == ControlType.Hyperlink)
        {
            if (!name.StartsWith("View cited assistant text:", StringComparison.Ordinal)) return null;
            // The citation shares its group with the comment edit button.
            var group = TreeWalker.ControlViewWalker.GetParent(element);
            return group != null && group.Current.ControlType == ControlType.Group ? group : element;
        }

        if (element.Current.ControlType == ControlType.ComboBox)
        {
            if (!name.StartsWith("Code language:", StringComparison.Ordinal)) return null;
            var group = TreeWalker.ControlViewWalker.GetParent(element);
            return group != null && group.Current.ControlType == ControlType.Group ? group : element;
        }

        // Folder attachments and @file mentions are path previews inside the
        // composer, with their visible label grouped under the preview.
        if (name.StartsWith("Preview ", StringComparison.Ordinal))
        {
            var group = TreeWalker.ControlViewWalker.GetParent(element);
            if (group != null && group.Current.ControlType == ControlType.Group) return group;
        }

        if (name.StartsWith("File attachment,", StringComparison.Ordinal) ||
            name.StartsWith("Image attachment,", StringComparison.Ordinal) ||
            (name.StartsWith("Skill ", StringComparison.Ordinal) && name.EndsWith(". Show details", StringComparison.Ordinal)))
            return element;
        return null;
    }

    private static bool ContainsInlineObject(TextPattern document, TextPatternRange range, AutomationElement[] inlineObjects)
    {
        var images = range.GetChildren().Where(child => child.Current.ControlType == ControlType.Image);
        foreach (var attachment in images.Concat(inlineObjects))
        {
            var attachmentRange = document.RangeFromChild(attachment);
            if (attachmentRange != null && Overlaps(range, attachmentRange)) return true;
        }
        return false;
    }

    private static TextPatternRange GetTextRegion(TextPattern document, TextPatternRange whole, TextPatternRange caret,
        AutomationElement editor, AutomationElement[] inlineObjects,
        out string precedingLabel, out string followingLabel)
    {
        precedingLabel = null;
        followingLabel = null;
        var region = whole.Clone();
        // Chromium can expose an image in the accessibility tree but omit it
        // from GetChildren on the text range when it sits inside a widget.
        var rangeChildren = whole.GetChildren();
        var hasObjectMarker = whole.GetText(ContextLimit + 1).IndexOf('\ufffc') >= 0;
        if (hasObjectMarker)
            rangeChildren = editor.FindAll(TreeScope.Descendants,
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Image)).Cast<AutomationElement>().ToArray();
        var attachments = rangeChildren.Where(child => child.Current.ControlType == ControlType.Image)
            .Concat(inlineObjects).ToArray();
        var hasLists = editor.FindFirst(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.List)) != null;
        if (attachments.Length == 0 && !hasObjectMarker && !hasLists) return region;
        var anchor = caret.Clone();
        // At a paragraph boundary Chromium can report the caret inside the
        // preceding widget. Anchor comparison just inside the current text.
        var paragraph = caret.Clone();
        paragraph.ExpandToEnclosingUnit(TextUnit.Paragraph);
        if (!String.IsNullOrWhiteSpace(paragraph.GetText(2)))
        {
            var inside = paragraph.Clone();
            inside.MoveEndpointByRange(TextPatternRangeEndpoint.End, inside, TextPatternRangeEndpoint.Start);
            inside.Move(TextUnit.Character, 1);
            if (CaretInside(inside, paragraph) &&
                caret.CompareEndpoints(TextPatternRangeEndpoint.Start, inside, TextPatternRangeEndpoint.Start) < 0)
                anchor = inside;
        }
        foreach (var attachment in attachments)
        {
            var attachmentRange = document.RangeFromChild(attachment);
            if (attachmentRange == null) throw AttachmentSelection();
            // Chromium sometimes reports a non-editable attachment group as
            // writable. Include its controls when the caret is outside it.
            // The chip is itself a button. Expanding it to an ancestor
            // can include editable text when the caret is at the field's end.
            var parent = attachment.Current.ControlType == ControlType.Image
                ? TreeWalker.RawViewWalker.GetParent(attachment)
                : null;
            while (parent != null && !parent.Equals(editor))
            {
                var parentRange = document.RangeFromChild(parent);
                if (parentRange == null || CaretInside(anchor, parentRange)) break;
                var attachmentGroup = parent.Current.ControlType == ControlType.Group;
                if (!attachmentGroup && !Equals(parentRange.GetAttributeValue(TextPattern.IsReadOnlyAttribute), true)) break;
                attachmentRange = parentRange;
                parent = TreeWalker.RawViewWalker.GetParent(parent);
            }
            if (!Overlaps(region, attachmentRange)) continue;
            if (anchor.CompareEndpoints(TextPatternRangeEndpoint.Start, attachmentRange, TextPatternRangeEndpoint.Start) <= 0)
            {
                followingLabel = attachmentRange.GetText(SelectionLimit + 1).Trim('\r', '\n');
                region.MoveEndpointByRange(TextPatternRangeEndpoint.End, attachmentRange, TextPatternRangeEndpoint.Start);
            }
            else if (anchor.CompareEndpoints(TextPatternRangeEndpoint.Start, attachmentRange, TextPatternRangeEndpoint.End) >= 0)
            {
                precedingLabel = attachmentRange.GetText(SelectionLimit + 1).Trim('\r', '\n');
                region.MoveEndpointByRange(TextPatternRangeEndpoint.Start, attachmentRange, TextPatternRangeEndpoint.End);
            }
            else
                throw AttachmentSelection();
        }
        if (hasLists || (hasObjectMarker && region.GetText(ContextLimit + 1).IndexOf('\ufffc') >= 0))
        {
            // Chromium may represent rich inline content, such as code, as an
            // object even when no corresponding child is exposed. Lists also
            // carry formatting that a whole-section plain-text paste can lose.
            // Keep the edit in the caret's paragraph in either case.
            if (paragraph.CompareEndpoints(TextPatternRangeEndpoint.Start, region, TextPatternRangeEndpoint.Start) < 0 ||
                paragraph.CompareEndpoints(TextPatternRangeEndpoint.End, region, TextPatternRangeEndpoint.End) > 0 ||
                paragraph.GetText(SelectionLimit + 1).IndexOf('\ufffc') >= 0)
                throw AttachmentSelection();
            region = paragraph;
        }
        if (!region.Compare(whole))
        {
            // Ending at the attachment's boundary can put the paste caret
            // inside a non-editable widget. Keep the surrounding line breaks.
            var text = region.GetText(SelectionLimit + 1);
            if (text.Length <= SelectionLimit)
            {
                var trimmed = text.Trim('\r', '\n');
                if (trimmed.Length == 0) throw AttachmentSelection();
                var leading = text.Length - text.TrimStart('\r', '\n').Length;
                var trailing = text.Length - text.TrimEnd('\r', '\n').Length;
                if (trailing > 0) region.MoveEndpointByUnit(TextPatternRangeEndpoint.End, TextUnit.Character, -trailing);
                if (leading > 0) region.MoveEndpointByUnit(TextPatternRangeEndpoint.Start, TextUnit.Character, leading);
                if (region.GetText(SelectionLimit + 1) != trimmed) throw AttachmentSelection();
            }
        }
        return region;
    }

    private static bool CaretInside(TextPatternRange caret, TextPatternRange region)
    {
        return caret.CompareEndpoints(TextPatternRangeEndpoint.Start, region, TextPatternRangeEndpoint.Start) > 0 &&
            caret.CompareEndpoints(TextPatternRangeEndpoint.Start, region, TextPatternRangeEndpoint.End) < 0;
    }

    private static TextPatternRange SelectTextRegion(TextPattern document, TextPatternRange region, TextPatternRange caret,
        AutomationElement editor, bool writableEdit, Func<bool> safe, Action syncSelection, AutomationElement[] inlineObjects,
        string precedingLabel, string followingLabel)
    {
        var text = region.GetText(SelectionLimit + 1);
        if (syncSelection == null || !IsWritable(region, writableEdit) || String.IsNullOrWhiteSpace(text) ||
            text.Length > SelectionLimit || text.IndexOf('\ufffc') >= 0 || text.IndexOf('\0') >= 0)
            throw AttachmentSelection();
        var previous = document.GetSelection();
        if (previous == null || previous.Length != 1 || !previous[0].Compare(caret) ||
            !editor.Equals(AutomationElement.FocusedElement) || !safe())
            throw Changed();
        var prefix = OutsideText(document, region, TextPatternRangeEndpoint.Start);
        var suffix = OutsideText(document, region, TextPatternRangeEndpoint.End);
        region.Select();
        var synced = false;
        for (var attempt = 0; attempt < 8; attempt++)
        {
            if (!safe() || !editor.Equals(AutomationElement.FocusedElement)) throw Changed();
            var selected = document.GetSelection();
            if (selected != null && selected.Length == 1 && !ContainsInlineObject(document, selected[0], inlineObjects) &&
                (MatchesRegion(document, selected[0], region, text, prefix, suffix) ||
                 MatchesSnappedRegion(region, selected[0], precedingLabel, followingLabel)))
            {
                if (synced) return selected[0];
                // Chromium can change the accessibility endpoints after its
                // editor catches up. Capture the selection after that update.
                syncSelection();
                synced = true;
            }
            if (attempt < 7) Thread.Sleep(50);
        }
        throw AttachmentSelection();
    }

    private static bool MatchesRegion(TextPattern document, TextPatternRange selected, TextPatternRange region,
        string text, string prefix, string suffix)
    {
        return selected.GetText(SelectionLimit + 1) == text && (selected.Compare(region) ||
            (OutsideText(document, selected, TextPatternRangeEndpoint.Start) == prefix &&
             OutsideText(document, selected, TextPatternRangeEndpoint.End) == suffix));
    }

    private static bool MatchesSnappedRegion(TextPatternRange region, TextPatternRange selected,
        string precedingLabel, string followingLabel)
    {
        // Chromium can expose the tail of a chip's label as range text, then
        // snap past that label on selection. Accept only the chip's text and
        // virtual line breaks as differences at the two ends.
        return Overlaps(region, selected) &&
            MatchesInlineEdge(region, selected, TextPatternRangeEndpoint.Start, precedingLabel) &&
            MatchesInlineEdge(region, selected, TextPatternRangeEndpoint.End, followingLabel);
    }

    private static bool MatchesInlineEdge(TextPatternRange region, TextPatternRange selected,
        TextPatternRangeEndpoint endpoint, string label)
    {
        var comparison = selected.CompareEndpoints(endpoint, region, endpoint);
        if (comparison == 0) return true;
        var isStart = endpoint == TextPatternRangeEndpoint.Start;
        var difference = region.Clone();
        difference.MoveEndpointByRange(TextPatternRangeEndpoint.Start, comparison > 0 ? region : selected, endpoint);
        difference.MoveEndpointByRange(TextPatternRangeEndpoint.End, comparison > 0 ? selected : region, endpoint);
        var fragment = difference.GetText(SelectionLimit + 1).Trim('\r', '\n');
        if (fragment.Length == 0) return true;
        var contracted = isStart ? comparison > 0 : comparison < 0;
        if (!contracted || label == null) return false;
        return isStart ? label.EndsWith(fragment, StringComparison.Ordinal) : label.StartsWith(fragment, StringComparison.Ordinal);
    }

    private static string OutsideText(TextPattern document, TextPatternRange range, TextPatternRangeEndpoint side)
    {
        var outside = document.DocumentRange;
        var endpoint = side == TextPatternRangeEndpoint.Start ? TextPatternRangeEndpoint.End : TextPatternRangeEndpoint.Start;
        outside.MoveEndpointByRange(endpoint, range, side);
        var text = outside.GetText(ContextLimit + 1);
        if (text.Length > ContextLimit) throw AttachmentSelection();
        return text;
    }

    private static EditError AttachmentSelection()
    {
        return new EditError("Highlight only the draft text you want to edit, leaving inline items outside the selection.");
    }

    private static bool IsWritable(TextPatternRange range, bool writableEdit)
    {
        var attribute = range.GetAttributeValue(TextPattern.IsReadOnlyAttribute);
        return Equals(attribute, false) || (writableEdit && Equals(attribute, AutomationElement.NotSupported));
    }

    private static TextPatternRange SelectAll(TextPattern document, TextPatternRange caret, AutomationElement editor,
        bool writableEdit, Func<bool> safe, Action keyboardSelectAll)
    {
        var whole = document.DocumentRange;
        if (!IsWritable(whole, writableEdit))
            throw new EditError("Highlight a writable passage in this field and try again.");
        var text = whole.GetText(SelectionLimit + 1);
        if (String.IsNullOrWhiteSpace(text)) throw new EditError("This text field is empty.");
        if (text.IndexOf('\ufffc') >= 0) throw AttachmentSelection();
        if (text.Length > SelectionLimit || text.IndexOf('\0') >= 0)
            throw new EditError("Highlight a passage of up to 16,000 characters.");

        // Read and verify the editor's full range before guarded keyboard input.
        var previous = document.GetSelection();
        if (previous == null || previous.Length != 1 || !previous[0].Compare(caret) ||
            !editor.Equals(AutomationElement.FocusedElement) || !safe())
            throw Changed();
        if (keyboardSelectAll == null) throw SelectManually();
        keyboardSelectAll();

        for (var attempt = 0; attempt < 8; attempt++)
        {
            if (!safe() || !editor.Equals(AutomationElement.FocusedElement)) throw Changed();
            var selected = document.GetSelection();
            if (selected != null && selected.Length == 1 && CoversWholeField(document, selected[0], text))
                return selected[0];
            if (attempt < 7) Thread.Sleep(50); // This runs on the UI Automation worker.
        }
        throw SelectManually();
    }

    private static bool CoversWholeField(TextPattern document, TextPatternRange range, string expected)
    {
        var actual = range.GetText(SelectionLimit + 1);
        if (String.IsNullOrWhiteSpace(actual) || actual.Length > SelectionLimit) return false;
        if (actual == expected && range.Compare(document.DocumentRange)) return true;
        // Providers can return different range endpoints around a terminal
        // line break. Verify the selected text and that no prose was left out.
        var before = document.DocumentRange;
        before.MoveEndpointByRange(TextPatternRangeEndpoint.End, range, TextPatternRangeEndpoint.Start);
        var after = document.DocumentRange;
        after.MoveEndpointByRange(TextPatternRangeEndpoint.Start, range, TextPatternRangeEndpoint.End);
        return CoversWholeField(expected, actual, before.GetText(1), after.GetText(33));
    }

    internal static bool CoversWholeField(string expected, string selected, string before, string after)
    {
        return before.Length == 0 && after.Length < 33 && after.Trim('\r', '\n').Length == 0 &&
            NormalizeLineBreaks(expected) == NormalizeLineBreaks(selected + after);
    }

    private static string NormalizeLineBreaks(string text)
    {
        return text.Replace("\r\n", "\n").Replace('\r', '\n').TrimEnd('\n');
    }

    private static Rectangle GetFieldBounds(AutomationElement editor)
    {
        try
        {
            var bounds = editor.Current.BoundingRectangle;
            if (bounds.IsEmpty || Double.IsNaN(bounds.Left) || Double.IsNaN(bounds.Top) ||
                Double.IsNaN(bounds.Right) || Double.IsNaN(bounds.Bottom) ||
                bounds.Left < -100000 || bounds.Top < -100000 || bounds.Right > 100000 || bounds.Bottom > 100000)
                return Rectangle.Empty;
            return Rectangle.FromLTRB((int)Math.Ceiling(bounds.Left), (int)Math.Ceiling(bounds.Top),
                (int)Math.Floor(bounds.Right), (int)Math.Floor(bounds.Bottom));
        }
        catch (ElementNotAvailableException) { return Rectangle.Empty; }
        catch (InvalidOperationException) { return Rectangle.Empty; }
        catch (System.Runtime.InteropServices.COMException) { return Rectangle.Empty; }
    }

    private static EditError SelectManually()
    {
        return new EditError("This editor could not select the field automatically. Highlight the text and try again.");
    }

    internal static EditError Changed()
    {
        return new EditError("The window or selection changed. Select the text again.");
    }

    private static EditError Unsupported()
    {
        return new EditError("This field does not expose a safe editable selection.");
    }
}
