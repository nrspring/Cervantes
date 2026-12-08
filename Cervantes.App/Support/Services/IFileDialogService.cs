namespace Cervantes.App.Support.Services;

public interface IFileDialogService
{
    /// <summary>Prompts for one JPG or PNG and reads it. Returns null when the user cancels.</summary>
    Task<byte[]?> PickImageToOpen();

    /// <summary>Prompts for where to save a PDF. Returns null when the user cancels.</summary>
    Task<string?> PickPdfToSave(string suggestedName);

    /// <summary>Prompts for where to save a zip. Returns null when the user cancels.</summary>
    Task<string?> PickZipToSave(string suggestedName);

    /// <summary>Opens a file in whatever the computer opens it with. False if it could not be.</summary>
    bool Open(string path);
}
