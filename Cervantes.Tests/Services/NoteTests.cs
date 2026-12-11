using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Characters.Dto;
using Cervantes.Services.Export.Implementations;
using Cervantes.Services.Notes.Dto;
using Cervantes.Services.Scenes.Dto;
using Cervantes.Services.Support;

namespace Cervantes.Tests.Services;

public class NoteTests
{
    [Fact]
    public void Target_NamesTheKindOfCard()
    {
        Assert.Equal("Scene “Duel”", NoteText.Target(new SceneDto([]) { Name = "Duel" }));
        Assert.Equal("Character “Ada”", NoteText.Target(new CharacterDto([]) { Name = "Ada" }));
        Assert.Equal("Chapter “One”", NoteText.Target(new ChapterDto([]) { Name = "One" }));
    }

    [Fact]
    public void Target_UsesThePlaceholderForAnUnnamedCard()
    {
        Assert.Equal("Scene “(new scene)”", NoteText.Target(new SceneDto([])));
    }

    [Fact]
    public void AttachedTo_SaysSoWhenThereIsNothing()
    {
        Assert.Equal("Not attached to anything", NoteText.AttachedTo([]));
    }

    [Fact]
    public void AttachedTo_JoinsTheTargets()
    {
        Assert.Equal("Attached to A; B", NoteText.AttachedTo(["A", "B"]));
    }

    [Fact]
    public void Block_IsJustTheNameWhenThereIsNoText()
    {
        Assert.Equal("Idea", NoteText.Block(new NoteDto([]) { Name = "Idea", Text = "  \n " }));
    }

    [Fact]
    public void Block_PutsTheTextUnderTheNameWithWindowsLineEndings()
    {
        var block = NoteText.Block(new NoteDto([]) { Name = "Idea", Text = "one\ntwo\n\n" });

        Assert.Equal("Idea\r\none\r\ntwo", block);
    }

    [Fact]
    public void DisplayName_FallsBackWhenUnnamed()
    {
        Assert.Equal("(new note)", new NoteDto([]).DisplayName);
        Assert.Equal("Idea", new NoteDto([]) { Name = "Idea" }.DisplayName);
    }

    [Fact]
    public void Excerpt_IsOneLineWithTheBreaksCollapsed()
    {
        var note = new NoteDto([]) { Text = "\n  first line\r\n\tsecond line" };

        Assert.Equal("first line second line", note.Excerpt);
    }

    [Fact]
    public void Excerpt_IsCutToOneHundredCharacters()
    {
        var note = new NoteDto([]) { Text = new string('x', 250) };

        Assert.Equal(100, note.Excerpt.Length);
    }

    [Fact]
    public void Excerpt_OfNoTextIsEmpty()
    {
        Assert.Equal(string.Empty, new NoteDto([]).Excerpt);
    }

    [Theory]
    [InlineData(null, null, true)]
    [InlineData("  ", "\n", true)]
    [InlineData("n", null, false)]
    [InlineData(null, "t", false)]
    public void IsBlank(string? name, string? text, bool blank)
    {
        Assert.Equal(blank, new NoteDto([]) { Name = name, Text = text }.IsBlank);
    }

    [Fact]
    public void ANewCardStartsAtTheMinimumSize()
    {
        var note = new NoteDto([]);

        Assert.Equal(ICanvasCard.MIN_WIDTH, note.Width);
        Assert.Equal(ICanvasCard.MIN_HEIGHT, note.Height);
    }

    [Fact]
    public void OperationResult_CarriesTheReasonForARefusal()
    {
        Assert.True(OperationResult.Success().Succeeded);

        var refused = OperationResult.Refused("No.");
        Assert.False(refused.Succeeded);
        Assert.Equal("No.", refused.Reason);
    }
}
