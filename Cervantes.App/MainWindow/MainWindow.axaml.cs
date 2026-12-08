using Avalonia.Controls;
using Avalonia.Data;
using Cervantes.App.Sections.Stories;

namespace Cervantes.App.MainWindow;

public partial class MainWindow : Window
{
    private bool _mayClose;

    public MainWindow()
    {
        InitializeComponent();

        // The canvas has the whole window, so the title bar is what says which story is open.
        var app = $"Cervantes - {VersionInfo.VERSION}";
        Bind(TitleProperty, new Binding("CurrentViewModel.EditPanel.CurrentItem.DisplayName")
        {
            StringFormat = $"{{0}} - {app}",
            FallbackValue = app,
            TargetNullValue = app
        });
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
