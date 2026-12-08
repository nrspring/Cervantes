using CommunityToolkit.Mvvm.Input;
using Cervantes.App.Support.ExtensionMethods;

namespace Cervantes.App.Sections.Stories.Export;

/// <summary>Saving the whole story as text files in a zip, which has nothing to choose but where.</summary>
public partial class ExportViewModel
{
    [RelayCommand]
    private async Task SaveText()
    {
        var story = page.EditPanel.CurrentItem;
        if (story is null || story.IsNew)
            return;

        var storyId = story.StoryId;
        var path = await fileDialogService.PickZipToSave($"{FileName(story.DisplayName)}.zip");
        if (path is null)
            return;

        try
        {
            // The zip is made from what is stored.
            await page.Unsaved.SaveNow();
            var zip = await textExportService.Zip(storyId);
            await Task.Run(() => Write(path, zip));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Warn("Cannot save the zip", ex.Message);
            return;
        }

        if (page.Unsaved.AnythingPending)
            Warn("Saved, but not quite everything", "What can't be saved yet is in the zip as it was last saved.");
        else
            notificationManager.ShowSaved("Story exported", path);
    }
}
