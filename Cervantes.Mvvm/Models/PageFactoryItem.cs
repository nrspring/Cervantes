using Avalonia.Controls;
using Cervantes.Mvvm.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cervantes.Mvvm.Models
{
    public class PageFactoryItem
    {
        public required string Name { get; set; }
        public required PageViewModel PageViewModel { get; set; }
        public required Control Control { get; set; }

    }
}
