namespace Cervantes.Services.Chapters;

/// <summary>What is wrong with an arrow from one chapter to another.</summary>
public enum ChapterPathFault
{
    None,

    /// <summary>Following the arrows on from it leads back to where it starts, so the book would never end.</summary>
    Loop,

    /// <summary>The chapter it starts from already leads somewhere else.</summary>
    SecondWayOn
}

/// <summary>
/// The two rules of the arrows between chapters, so that they read as a book: a chapter leads to one other at most,
/// and never back round to one already passed. Chapters may be any thing that tells one from another.
/// </summary>
public static class ChapterPaths
{
    /// <summary>
    /// What an arrow from <paramref name="from"/> to <paramref name="to"/> would break, among the arrows there are. If
    /// that arrow is already one of them, it is judged as it stands. A loop is reported before a second way on, as
    /// taking the other arrow away would not cure it.
    /// </summary>
    public static ChapterPathFault Check<T>(IReadOnlyCollection<(T From, T To)> arrows, T from, T to) where T : notnull
    {
        var same = EqualityComparer<T>.Default;

        if (Leads(arrows, to, from))
            return ChapterPathFault.Loop;

        return arrows.Any(x => same.Equals(x.From, from) && !same.Equals(x.To, to))
            ? ChapterPathFault.SecondWayOn
            : ChapterPathFault.None;
    }

    // Whether following arrows on from the one chapter arrives at the other.
    private static bool Leads<T>(IReadOnlyCollection<(T From, T To)> arrows, T start, T goal) where T : notnull
    {
        var onwards = arrows.ToLookup(x => x.From, x => x.To);
        var seen = new HashSet<T>();
        var next = new Stack<T>([start]);

        while (next.TryPop(out var at))
        {
            if (EqualityComparer<T>.Default.Equals(at, goal))
                return true;

            if (!seen.Add(at))
                continue;

            foreach (var after in onwards[at])
                next.Push(after);
        }

        return false;
    }
}
