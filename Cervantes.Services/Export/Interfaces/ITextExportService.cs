namespace Cervantes.Services.Export.Interfaces;

public interface ITextExportService
{
    /// <summary>
    /// A zip of what is stored of the story, checkpoints not among it: a folder for each draft, in it folders of
    /// Chapters, Scenes and Characters, and in those a text file for each. The chapters that the arrows from Start
    /// arrive at are numbered in the order the book reads.
    /// </summary>
    Task<byte[]> Zip(int storyId);
}
