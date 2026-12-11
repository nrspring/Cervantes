using CommunityToolkit.Mvvm.ComponentModel;

namespace Cervantes.Mvvm.ViewModels;

public abstract partial class SpinningViewModelBase : ObservableObject
{
    [ObservableProperty]
    private bool isSpinning;
}
