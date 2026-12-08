using Avalonia.Controls;

namespace Cervantes.App.Sections.Stories.Export;

public partial class ExportView : UserControl
{
    public ExportView() => InitializeComponent();

    /// <summary>Puts the cursor in the window, so Escape works as soon as it is up.</summary>
    public void FocusClose() => this.FindControl<Button>("CloseButton")?.Focus();
}
