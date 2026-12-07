using NRS.Mvvm.Implementations;
using NRS.Mvvm.Interfaces;
using NRS.Mvvm.Models;
using Cervantes.App.Sections.Dashboard;
using Cervantes.App.Support.Constants;

namespace Cervantes.App.Support.Services;

public class CervantesPageFactory : PageFactory
{
    public override Task PopulatePageViewModelFactories(ISendMessage mainWindow)
    {
        // Menu order follows registration order.
        _pageViewModelFactories.Add(new PageFactoryItemGenerator
        {
            Title = "Dashboard",
            ShortTitle = "DB",
            Name = SectionConstants.DASHBOARD,
            FactoryFunction = () => new PageFactoryItem
            {
                Name = SectionConstants.DASHBOARD,
                PageViewModel = new DashboardViewModel(mainWindow),
                Control = new DashboardView()
            }
        });

        return Task.CompletedTask;
    }
}
