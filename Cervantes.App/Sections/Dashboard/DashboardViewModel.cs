using System.Globalization;
using NRS.Mvvm.Interfaces;
using NRS.Mvvm.ViewModels;

namespace Cervantes.App.Sections.Dashboard;

public partial class DashboardViewModel(ISendMessage mainWindow) : PageViewModel(mainWindow)
{
    /// <summary>Today, written out, under the page title.</summary>
    public string TodayText { get; } = DateTime.Today.ToString("dddd, MMMM d, yyyy", CultureInfo.CurrentCulture);
}
