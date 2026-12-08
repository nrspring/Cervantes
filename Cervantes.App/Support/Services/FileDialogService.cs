using System.ComponentModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace Cervantes.App.Support.Services;

public class FileDialogService : IFileDialogService
{
    public async Task<byte[]?> PickImageToOpen()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } window })
            return null;

        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choose an image",
            AllowMultiple = false,
            FileTypeFilter = [new FilePickerFileType("JPG or PNG image") { Patterns = ["*.jpg", "*.jpeg", "*.png"] }]
        });

        if (files.Count == 0)
            return null;

        await using var stream = await files[0].OpenReadAsync();
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    public Task<string?> PickPdfToSave(string suggestedName) =>
        PickWhereToSave("Save the PDF", suggestedName, "pdf", "PDF document");

    public Task<string?> PickZipToSave(string suggestedName) =>
        PickWhereToSave("Save the text files", suggestedName, "zip", "Zip archive");

    private static async Task<string?> PickWhereToSave(string title, string suggestedName, string extension, string kind)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: { } window })
            return null;

        var file = await window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = suggestedName,
            DefaultExtension = extension,
            ShowOverwritePrompt = true,
            FileTypeChoices = [new FilePickerFileType(kind) { Patterns = [$"*.{extension}"] }]
        });

        return file?.TryGetLocalPath();
    }

    public bool Open(string path)
    {
        try
        {
            using var started = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            return true;
        }
        catch (Exception ex) when (ex is Win32Exception or FileNotFoundException or InvalidOperationException)
        {
            return false;
        }
    }
}
