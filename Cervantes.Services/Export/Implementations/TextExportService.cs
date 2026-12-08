using System.IO.Compression;
using System.Text;
using Cervantes.Services.Chapters.Dto;
using Cervantes.Services.Chapters.Interfaces;
using Cervantes.Services.Characters.Interfaces;
using Cervantes.Services.Drafts.Interfaces;
using Cervantes.Services.Export.Interfaces;
using Cervantes.Services.Scenes.Interfaces;
using Cervantes.Services.StartNodes.Interfaces;
using Cervantes.Services.Support;

namespace Cervantes.Services.Export.Implementations;

public class TextExportService(
    IDraftService draftService,
    IChapterService chapterService,
    IChapterLinkService chapterLinkService,
    ISceneService sceneService,
    ICharacterService characterService,
    IStartNodeService startNodeService) : ITextExportService
{
    // Of a file or folder name. A longer one risks a path too long to unpack.
    private const int NAME_LENGTH = 80;

    // Names Windows keeps for itself, whatever follows a dot.
    private static readonly HashSet<string> Reserved = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    public async Task<byte[]> Zip(int storyId)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            var drafts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var draft in await draftService.GetDrafts(storyId, []))
            {
                var folder = Unused(drafts, FileName(draft.DisplayName));

                AddFolder(zip, $"{folder}/Chapters/", await Chapters(draft.DraftId));

                var scenes = await sceneService.GetScenes(draft.DraftId, []);
                AddFolder(zip, $"{folder}/Scenes/", scenes.OrderBy(x => x.Top).ThenBy(x => x.Left)
                    .Select(x => (FileName(x.DisplayName), Page(x.DisplayName, (null, x.Description)))));

                var characters = await characterService.GetCharacters(draft.DraftId, []);
                AddFolder(zip, $"{folder}/Characters/", characters
                    .OrderBy(x => x.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                    .Select(x => (FileName(x.DisplayName), Page(x.DisplayName,
                        ("Physical description", x.PhysicalDescription),
                        ("Speaking style", x.SpeakingStyle),
                        ("Mannerisms", x.Mannerisms),
                        ("Arc", x.Arc),
                        ("Miscellaneous", x.Miscellaneous)))));
            }
        }

        return buffer.ToArray();
    }

    // The ones on the path first, numbered as the PDF numbers them; then the rest, as they lie on the canvas.
    private async Task<IEnumerable<(string Name, string Text)>> Chapters(int draftId)
    {
        var chapters = await chapterService.GetChapters(draftId, []);
        var byId = chapters.ToDictionary(x => x.ChapterId);
        var joins = (await chapterLinkService.GetLinks(draftId))
            .Select(x => ((ICanvasCard)byId[x.FromChapterId], (ICanvasCard)byId[x.ToChapterId]))
            .ToList();

        List<ChapterDto> path = (await startNodeService.Get(draftId))?.ChapterId is { } id && byId.TryGetValue(id, out var first)
            ? BookService.Walk(first, joins, [])
            : [];
        var digits = Math.Max(2, path.Count.ToString().Length);

        var numbered = path.Select((x, i) => ($"{(i + 1).ToString().PadLeft(digits, '0')} - {FileName(x.DisplayName)}", Page(x.DisplayName, (null, x.Text))));
        var others = chapters.Except(path).OrderBy(x => x.Top).ThenBy(x => x.Left)
            .Select(x => (FileName(x.DisplayName), Page(x.DisplayName, (null, x.Text))));

        return numbered.Concat(others);
    }

    private static void AddFolder(ZipArchive zip, string folder, IEnumerable<(string Name, string Text)> files)
    {
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, text) in files)
        {
            using var writer = new StreamWriter(zip.CreateEntry($"{folder}{Unused(taken, name)}.txt").Open(), new UTF8Encoding(false));
            writer.Write(text);
        }

        // An empty folder needs an entry of its own to be there at all.
        if (taken.Count == 0)
            zip.CreateEntry(folder);
    }

    // The item's name, then each thing written about it that is not blank, under its label if it has one.
    private static string Page(string title, params (string? Label, string? Text)[] fields)
    {
        var page = new StringBuilder().Append(title.Trim()).Append("\r\n");
        foreach (var (label, text) in fields)
        {
            if (string.IsNullOrWhiteSpace(text))
                continue;

            page.Append("\r\n");
            if (label is not null)
                page.Append(label).Append(":\r\n");
            page.Append(text.ReplaceLineEndings("\r\n").TrimEnd()).Append("\r\n");
        }

        return page.ToString();
    }

    private static string FileName(string name)
    {
        var clean = string.Concat(name.Split(Path.GetInvalidFileNameChars())).Trim();
        if (clean.Length > NAME_LENGTH)
            clean = clean[..(char.IsHighSurrogate(clean[NAME_LENGTH - 1]) ? NAME_LENGTH - 1 : NAME_LENGTH)];

        clean = clean.TrimEnd('.', ' ');
        if (clean.Length == 0)
            return "Untitled";

        return Reserved.Contains(clean.Split('.')[0].TrimEnd()) ? $"_{clean}" : clean;
    }

    // The name, or the name with the first number that makes it one not yet used.
    private static string Unused(HashSet<string> taken, string name)
    {
        var free = name;
        for (var number = 2; !taken.Add(free); number++)
            free = $"{name} ({number})";

        return free;
    }
}
