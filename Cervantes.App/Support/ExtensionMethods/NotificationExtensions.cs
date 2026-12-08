using Avalonia.Controls.Notifications;

namespace Cervantes.App.Support.ExtensionMethods;

public static class NotificationExtensions
{
    /// <summary>
    /// Says what was saved, in place of NRS's general "Save Successful". Shown in the corner with a brass tick.
    /// </summary>
    public static void ShowSaved(this INotificationManager manager, string title, string message) =>
        manager.Show(new Notification(title, message, NotificationType.Success));
}
