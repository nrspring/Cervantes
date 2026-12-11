using Avalonia.Controls;
using Cervantes.Mvvm.Models;
using Cervantes.Mvvm.ViewModels;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Cervantes.Mvvm.Interfaces
{
    public interface IPageFactory
    {
        Task<PageFactoryItem> GetPage(ISendMessage mainWindow, string pageName, bool useNew = false);
        List<PageFactoryCatalogItem> GetPageCatalog(ISendMessage mainWindow);
        Task PopulatePageViewModelFactories(ISendMessage mainWindow);
    }
}