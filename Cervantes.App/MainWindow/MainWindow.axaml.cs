using Avalonia.Controls;

namespace Cervantes.App.MainWindow;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Title = $"Cervantes - {VersionInfo.VERSION}";
    }
}
