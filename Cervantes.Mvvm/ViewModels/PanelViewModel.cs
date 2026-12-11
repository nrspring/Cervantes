using Avalonia.Controls.Notifications;
using Cervantes.Mvvm.Interfaces;
using System.Threading.Tasks;

namespace Cervantes.Mvvm.ViewModels;

public abstract partial class PanelViewModel(PageViewModel parent, INotificationManager notificationManager) : SpinningViewModelBase, ISendMessage
{
    public PageViewModel Parent { get; } = parent;
    protected INotificationManager NotificationManager { get; } = notificationManager;

    public virtual Task SendMessage(object parent, string message, object? data = null) => Task.CompletedTask;

    public virtual Task Initialize() => Task.CompletedTask;
}
