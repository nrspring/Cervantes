namespace Cervantes.Services.Export.Interfaces;

public interface ITextExportService
{
    /// <summary>
    /// A zip of what is stored of the story, checkpoints not among it: a folder for each draft, in it folders of
    /// Chapters, Scenes and Characters, and in those a text file for each. The chapters that the arrows from Start
    /// arrive at are numbered in the order the book reads.
    /// A note's text is added to each chapter, scene and character it is attached to, and each draft's folder has a
    /// Notes file listing every note and what it is attached to.
    /// </summary>
    Task<byte[]> Zip(int storyId);
}
