using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Cervantes.App.Support.Spelling;

/// <summary>
/// The spell checking of one text box. Only what is in sight is checked and marked. The word being typed is left
/// alone until the cursor leaves it, and a box that cannot be written in is not marked.
/// </summary>
internal sealed class TextBoxSpelling
{
    private const int SUGGESTIONS_OFFERED = 5;

    private readonly TextBox _box;
    private readonly SquiggleLayer _layer = new();
    private TextPresenter? _presenter;
    private ScrollViewer? _scroll;
    private object? _markedLayout;
    private bool _queued;
    private bool _listening;
    private bool _wrote;

    // Where the cursor was left by the last writing; the word ending there is still being typed.
    private int _writingAt = -1;

    public TextBoxSpelling(TextBox box)
    {
        _box = box;
        box.TemplateApplied += OnTemplateApplied;
        box.PropertyChanged += OnBoxChanged;
        box.AttachedToVisualTree += OnAttached;
        box.DetachedFromVisualTree += OnDetached;
        box.AddHandler(Control.ContextRequestedEvent, OnContextRequested, RoutingStrategies.Tunnel);

        // The style that asks for this may be applied after the box has been built.
        Find(box.GetVisualDescendants().OfType<TextPresenter>().FirstOrDefault(),
            box.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault());
        if (box.IsAttachedToVisualTree())
            Listen(true);
    }

    public void Remove()
    {
        _box.TemplateApplied -= OnTemplateApplied;
        _box.PropertyChanged -= OnBoxChanged;
        _box.AttachedToVisualTree -= OnAttached;
        _box.DetachedFromVisualTree -= OnDetached;
        _box.RemoveHandler(Control.ContextRequestedEvent, OnContextRequested);
        Listen(false);
        Find(null, null);
    }

    private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e) =>
        Find(e.NameScope.Find<TextPresenter>("PART_TextPresenter"), e.NameScope.Find<ScrollViewer>("PART_ScrollViewer"));

    private void Find(TextPresenter? presenter, ScrollViewer? scroll)
    {
        if (_presenter is not null)
            _presenter.LayoutUpdated -= OnLayout;
        if (_scroll is not null)
            _scroll.ScrollChanged -= OnScrolled;
        (_layer.Parent as Panel)?.Children.Remove(_layer);

        _presenter = presenter;
        _scroll = scroll;
        if (presenter?.Parent is not Panel panel)
            return;

        panel.Children.Add(_layer);
        presenter.LayoutUpdated += OnLayout;
        if (scroll is not null)
            scroll.ScrollChanged += OnScrolled;
        Queue();
    }

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e) => Listen(true);

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e) => Listen(false);

    // Only while on a page: Speller outlives every box.
    private void Listen(bool listen)
    {
        if (listen == _listening)
            return;

        _listening = listen;
        if (listen)
        {
            Speller.Changed += Queue;
            Queue();
        }
        else
        {
            Speller.Changed -= Queue;
        }
    }

    private void OnBoxChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TextBox.TextProperty)
        {
            _wrote = true;
            Queue();
        }
        else if (e.Property == TextBox.CaretIndexProperty || e.Property == TextBox.IsReadOnlyProperty
                 || e.Property == InputElement.IsFocusedProperty || e.Property == Visual.BoundsProperty)
        {
            Queue();
        }
    }

    // Text is laid out afresh when it, or the room for it, changes: the words are then somewhere else.
    private void OnLayout(object? sender, EventArgs e)
    {
        if (_box.IsEffectivelyVisible && !ReferenceEquals(_presenter?.TextLayout, _markedLayout))
            Queue();
    }

    private void OnScrolled(object? sender, ScrollChangedEventArgs e) => Queue();

    // Marked once the box has settled, however many things changed.
    private void Queue()
    {
        if (_queued)
            return;

        _queued = true;
        Dispatcher.UIThread.Post(Mark, DispatcherPriority.Background);
    }

    private void Mark()
    {
        _queued = false;
        if (_wrote)
        {
            _wrote = false;
            _writingAt = _box.IsFocused ? _box.CaretIndex : -1;
        }

        var text = _box.Text;
        if (_presenter is null || _box.IsReadOnly || string.IsNullOrEmpty(text) || !_box.IsEffectivelyVisible)
        {
            _layer.Lines = [];
            _markedLayout = null;
            return;
        }

        var layout = _presenter.TextLayout;
        _markedLayout = layout;

        var (from, to) = InSight(text.Length);
        var typing = _box.IsFocused && _box.CaretIndex == _writingAt ? _writingAt : -1;
        var offset = _presenter.TranslatePoint(default, _layer) ?? default;
        var baseline = layout.TextLines.Count > 0 ? layout.TextLines[0].Baseline : 0;
        var lines = new List<Rect>();

        foreach (var (start, paragraph) in Paragraphs(text, from, to))
        {
            foreach (var mistake in Speller.Check(paragraph))
            {
                if (start + mistake.End == typing)
                    continue;

                foreach (var place in layout.HitTestTextRange(start + mistake.Start, mistake.Length))
                    lines.Add(new Rect(place.X + offset.X, place.Y + offset.Y + baseline + 2, place.Width, 3));
            }
        }

        _layer.Lines = lines;
    }

    // The part of the text in the lines that can be seen.
    private (int From, int To) InSight(int length)
    {
        if (_scroll is null || _scroll.TranslatePoint(default, _presenter!) is not { } corner)
            return (0, length);

        var top = corner.Y;
        var bottom = top + _scroll.Viewport.Height;
        var (from, to, y) = (-1, 0, 0d);
        foreach (var line in _presenter!.TextLayout.TextLines)
        {
            if (y + line.Height >= top && y <= bottom)
            {
                if (from < 0)
                    from = line.FirstTextSourceIndex;
                to = line.FirstTextSourceIndex + line.Length;
            }

            y += line.Height;
        }

        return from < 0 ? (0, 0) : (Math.Min(from, length), Math.Min(to, length));
    }

    // Every paragraph with any of itself between the two places, and where it starts.
    private static IEnumerable<(int Start, string Paragraph)> Paragraphs(string text, int from, int to)
    {
        var start = from == 0 ? 0 : text.LastIndexOf('\n', from - 1) + 1;
        while (start < text.Length && start <= to)
        {
            var end = text.IndexOf('\n', start);
            if (end < 0)
                end = text.Length;

            yield return (start, text[start..end].TrimEnd('\r'));
            start = end + 1;
        }
    }

    // ───────────── Putting a word right ─────────────

    // A right click on a misspelled word, or the menu key with the cursor in one, offers spellings in place of the
    // usual menu. Anywhere else the usual menu comes up.
    private void OnContextRequested(object? sender, ContextRequestedEventArgs e)
    {
        var text = _box.Text;
        if (_presenter is null || _box.IsReadOnly || string.IsNullOrEmpty(text))
            return;

        var pointed = e.TryGetPosition(_presenter, out var point);
        var index = Math.Clamp(
            pointed ? _presenter.TextLayout.HitTestPoint(point).TextPosition : _box.CaretIndex, 0, text.Length);

        var (start, paragraph) = Paragraphs(text, index, index).FirstOrDefault();
        if (paragraph is null)
            return;

        foreach (var mistake in Speller.Check(paragraph))
        {
            if (index < start + mistake.Start || index > start + mistake.End)
                continue;

            var places = _presenter.TextLayout.HitTestTextRange(start + mistake.Start, mistake.Length).ToList();
            if (places.Count == 0 || pointed && !places.Any(x => x.Inflate(2).Contains(point)))
                continue;

            e.Handled = true;
            Offer(mistake with { Start = start + mistake.Start }, places[0]);
            return;
        }
    }

    private void Offer(SpellingMistake mistake, Rect place)
    {
        if (_layer.Parent is not Panel panel)
            return;

        var word = _box.Text!.Substring(mistake.Start, mistake.Length);
        var menu = new StackPanel { MinWidth = 190 };
        // The menu hangs inside the box, and would otherwise take the line height of the writing.
        TextBlock.SetLineHeight(menu, double.NaN);
        var flyout = new Flyout { Content = menu, Placement = PlacementMode.BottomEdgeAlignedLeft };
        flyout.FlyoutPresenterClasses.Add("Menu");

        void Row(string label, Action act, bool enabled = true, bool spelling = false)
        {
            var row = new Button { Content = label, IsEnabled = enabled };
            row.Classes.Add("MenuRow");
            if (spelling)
                row.Classes.Add("Spelling");
            row.Click += (_, _) =>
            {
                flyout.Hide();
                act();
            };
            menu.Children.Add(row);
        }

        void Rule()
        {
            var rule = new Border { Margin = new Thickness(8, 6) };
            rule.Classes.Add("Hairline");
            menu.Children.Add(rule);
        }

        if (mistake.Fix == SpellingFix.Delete)
        {
            Row("Delete repeated word", () => Delete(mistake), spelling: true);
        }
        else
        {
            var spellings = mistake.Fix == SpellingFix.Replace && mistake.Replacement is { } only
                ? [only]
                : Speller.Suggest(word).Take(SUGGESTIONS_OFFERED).ToList();

            foreach (var spelling in spellings)
                Row(spelling, () => Replace(mistake.Start, mistake.Length, spelling), spelling: true);

            if (spellings.Count == 0)
            {
                var none = new TextBlock { Text = "No suggestions.", Margin = new Thickness(12, 6) };
                none.Classes.Add("Caption");
                menu.Children.Add(none);
            }

            Rule();
            Row("Add to dictionary", () => Speller.Add(word));
            Row("Ignore", () => Speller.Ignore(word));
        }

        Rule();
        Row("Cut", _box.Cut, _box.CanCut);
        Row("Copy", _box.Copy, _box.CanCopy);
        Row("Paste", _box.Paste, _box.CanPaste);

        // Something the size of the word for the menu to hang from.
        var offset = _presenter!.TranslatePoint(default, panel) ?? default;
        var anchor = new Border
        {
            Width = place.Width,
            Height = place.Height,
            Margin = new Thickness(place.X + offset.X, place.Y + offset.Y, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            IsHitTestVisible = false
        };
        panel.Children.Add(anchor);
        panel.UpdateLayout();
        flyout.Closed += (_, _) =>
        {
            panel.Children.Remove(anchor);
            _box.Focus();
        };
        flyout.ShowAt(anchor);
    }

    // Written through the selection, as if typed, so that it can be undone.
    private void Replace(int start, int length, string with)
    {
        _box.SelectionStart = start;
        _box.SelectionEnd = start + length;
        _box.SelectedText = with;
    }

    private void Delete(SpellingMistake mistake)
    {
        var start = mistake.Start;
        while (start > 0 && _box.Text![start - 1] == ' ')
            start--;

        Replace(start, mistake.End - start, string.Empty);
    }
}
