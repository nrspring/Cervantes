using Avalonia.Controls;
using Cervantes.App.Sections.Stories;

namespace Cervantes.App.MainWindow;

public partial class MainWindow : Window
{
    private bool _mayClose;

    public MainWindow()
    {
        InitializeComponent();
        Title = $"Cervantes - {VersionInfo.VERSION}";
    }

    /// <summary>Closing with unsaved changes asks first.</summary>
    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);

        if (_mayClose || e.Cancel
            || DataContext is not MainWindowViewModel { CurrentViewModel: StoriesViewModel { Unsaved.AnythingPending: true } page })
            return;

        e.Cancel = true;

        // Closed from the taskbar while minimised, the question would not be seen.
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();

        _ = CloseOnceSettled(page);
    }

    private async Task CloseOnceSettled(StoriesViewModel page)
    {
        if (!await page.Unsaved.SettleBeforeClosing())
            return;

        _mayClose = true;
        Close();
    }
}
