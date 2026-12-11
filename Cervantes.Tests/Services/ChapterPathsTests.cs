using Cervantes.Services.Chapters;

namespace Cervantes.Tests.Services;

public class ChapterPathsTests
{
    private static IReadOnlyCollection<(string From, string To)> Arrows(params (string, string)[] arrows) => arrows;

    [Fact]
    public void AnArrowBetweenUnconnectedChaptersIsFine()
    {
        var arrows = Arrows(("A", "B"));

        Assert.Equal(ChapterPathFault.None, ChapterPaths.Check(arrows, "B", "C"));
    }

    [Fact]
    public void AnArrowToItselfIsALoop()
    {
        Assert.Equal(ChapterPathFault.Loop, ChapterPaths.Check(Arrows(), "A", "A"));
    }

    [Fact]
    public void AnArrowBackRoundIsALoop()
    {
        var arrows = Arrows(("A", "B"), ("B", "C"));

        Assert.Equal(ChapterPathFault.Loop, ChapterPaths.Check(arrows, "C", "A"));
    }

    [Fact]
    public void ASecondWayOnIsRefused()
    {
        var arrows = Arrows(("A", "B"));

        Assert.Equal(ChapterPathFault.SecondWayOn, ChapterPaths.Check(arrows, "A", "C"));
    }

    [Fact]
    public void AnArrowThatAlreadyExistsIsJudgedAsItStands()
    {
        var arrows = Arrows(("A", "B"));

        Assert.Equal(ChapterPathFault.None, ChapterPaths.Check(arrows, "A", "B"));
    }

    [Fact]
    public void ALoopIsReportedBeforeASecondWayOn()
    {
        // A already leads to X, and C -> A would close a loop too.
        var arrows = Arrows(("A", "X"), ("X", "C"));

        Assert.Equal(ChapterPathFault.Loop, ChapterPaths.Check(arrows, "C", "A"));
    }

    [Fact]
    public void Reached_FollowsTheArrowsOnAndIncludesTheStart()
    {
        var arrows = Arrows(("A", "B"), ("B", "C"), ("X", "Y"));

        var reached = ChapterPaths.Reached(arrows, "A");

        Assert.Equal(new[] { "A", "B", "C" }.Order(), reached.Order());
    }

    [Fact]
    public void Reached_StopsAtAnExistingLoop()
    {
        var arrows = Arrows(("A", "B"), ("B", "A"));

        Assert.Equal(2, ChapterPaths.Reached(arrows, "A").Count);
    }

    [Fact]
    public void Reached_OfAChapterWithNoArrowsIsJustThatChapter()
    {
        Assert.Equal(["A"], ChapterPaths.Reached(Arrows(), "A"));
    }
}
