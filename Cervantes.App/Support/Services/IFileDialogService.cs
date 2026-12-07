namespace Cervantes.App.Support.Services;

public interface IFileDialogService
{
    /// <summary>Prompts for one JPG or PNG and reads it. Returns null when the user cancels.</summary>
    Task<byte[]?> PickImageToOpen();
}
