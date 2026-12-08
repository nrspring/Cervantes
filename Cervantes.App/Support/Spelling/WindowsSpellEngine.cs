using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;

namespace Cervantes.App.Support.Spelling;

/// <summary>
/// The spell checker built into Windows, in the language the user's Windows is set to, or American English if that
/// has none. A word added here goes into the user's own Windows dictionary, which other programs read too.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsSpellEngine : ISpellEngine
{
    private const string FALLBACK_LANGUAGE = "en-US";

    private readonly ISpellChecker _checker;

    private WindowsSpellEngine(ISpellChecker checker) => _checker = checker;

    /// <summary>Null where Windows has no spell checker to offer.</summary>
    public static WindowsSpellEngine? TryCreate()
    {
        try
        {
            var factory = (ISpellCheckerFactory)new SpellCheckerFactory();
            var language = new[] { CultureInfo.CurrentUICulture.Name, FALLBACK_LANGUAGE }
                .FirstOrDefault(x => x.Length > 0 && factory.IsSupported(x));

            return language is null ? null : new WindowsSpellEngine(factory.CreateSpellChecker(language));
        }
        catch (COMException)
        {
            return null;
        }
    }

    public IReadOnlyList<SpellingMistake> Check(string text)
    {
        var found = new List<SpellingMistake>();
        var errors = _checker.Check(text);
        try
        {
            while (errors.Next(out var error) == 0 && error is not null)
            {
                var fix = error.CorrectiveAction switch
                {
                    CorrectiveAction.Replace => SpellingFix.Replace,
                    CorrectiveAction.Delete => SpellingFix.Delete,
                    _ => SpellingFix.Suggest
                };
                found.Add(new((int)error.StartIndex, (int)error.ErrorLength, fix,
                    fix == SpellingFix.Replace ? error.Replacement : null));
                Marshal.ReleaseComObject(error);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(errors);
        }

        return found;
    }

    public IReadOnlyList<string> Suggest(string word)
    {
        var suggestions = new List<string>();
        var list = _checker.Suggest(word);
        try
        {
            var next = new string[1];
            while (list.Next(1, next, IntPtr.Zero) == 0)
                suggestions.Add(next[0]);
        }
        finally
        {
            Marshal.ReleaseComObject(list);
        }

        return suggestions;
    }

    public void Add(string word) => _checker.Add(word);

    public void Ignore(string word) => _checker.Ignore(word);

    // ───────────── Windows' own interfaces (spellcheck.h) ─────────────
    // Methods must be declared in the order Windows has them. Those after the last one used are left out.

    [ComImport, Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC")]
    private class SpellCheckerFactory;

    [ComImport, Guid("8E018A9D-2415-4677-BF08-794EA61F94BB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellCheckerFactory
    {
        IEnumString SupportedLanguages { [return: MarshalAs(UnmanagedType.Interface)] get; }

        [return: MarshalAs(UnmanagedType.Bool)]
        bool IsSupported([MarshalAs(UnmanagedType.LPWStr)] string languageTag);

        [return: MarshalAs(UnmanagedType.Interface)]
        ISpellChecker CreateSpellChecker([MarshalAs(UnmanagedType.LPWStr)] string languageTag);
    }

    [ComImport, Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellChecker
    {
        string LanguageTag { [return: MarshalAs(UnmanagedType.LPWStr)] get; }

        [return: MarshalAs(UnmanagedType.Interface)]
        IEnumSpellingError Check([MarshalAs(UnmanagedType.LPWStr)] string text);

        [return: MarshalAs(UnmanagedType.Interface)]
        IEnumString Suggest([MarshalAs(UnmanagedType.LPWStr)] string word);

        void Add([MarshalAs(UnmanagedType.LPWStr)] string word);

        void Ignore([MarshalAs(UnmanagedType.LPWStr)] string word);
    }

    [ComImport, Guid("803E3BD4-2828-4410-8290-418D1D73C762"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEnumSpellingError
    {
        /// <summary>0 while there is another.</summary>
        [PreserveSig]
        int Next([MarshalAs(UnmanagedType.Interface)] out ISpellingError? error);
    }

    [ComImport, Guid("B7C82D61-FBE8-4B47-9B27-6C0D2E0DE0A3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISpellingError
    {
        uint StartIndex { get; }
        uint ErrorLength { get; }
        CorrectiveAction CorrectiveAction { get; }
        string Replacement { [return: MarshalAs(UnmanagedType.LPWStr)] get; }
    }

    private enum CorrectiveAction
    {
        None,
        GetSuggestions,
        Replace,
        Delete
    }
}
