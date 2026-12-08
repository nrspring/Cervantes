using Avalonia;
using Avalonia.Controls;

namespace Cervantes.App.Support.Spelling;

/// <summary>
/// <c>SpellCheck.IsEnabled="True"</c> on a text box marks the words in it that are misspelled, and offers spellings
/// for them on a right click. The styles of the boxes that are written in set it.
/// </summary>
public sealed class SpellCheck
{
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<SpellCheck, TextBox, bool>("IsEnabled");

    private static readonly AttachedProperty<TextBoxSpelling?> SpellingProperty =
        AvaloniaProperty.RegisterAttached<SpellCheck, TextBox, TextBoxSpelling?>("Spelling");

    static SpellCheck() => IsEnabledProperty.Changed.AddClassHandler<TextBox>((box, e) =>
    {
        var spelling = box.GetValue(SpellingProperty);
        if (e.NewValue is true && spelling is null)
            box.SetValue(SpellingProperty, new TextBoxSpelling(box));
        else if (e.NewValue is false && spelling is not null)
        {
            spelling.Remove();
            box.SetValue(SpellingProperty, null);
        }
    });

    public static bool GetIsEnabled(TextBox box) => box.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(TextBox box, bool value) => box.SetValue(IsEnabledProperty, value);
}
