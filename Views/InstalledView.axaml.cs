using Avalonia.Controls;
using Avalonia.Input;
using CsgoLegacyWorkshop.Models;
using CsgoLegacyWorkshop.ViewModels;

namespace CsgoLegacyWorkshop.Views;

public partial class InstalledView : UserControl
{
    public InstalledView()
    {
        InitializeComponent();
    }

    /// <summary>Listede bir haritaya çift tıklayınca oyunu o haritayla başlatır.</summary>
    private void OnMapDoubleTapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is not InstalledViewModel vm || vm.SelectedMap is null) return;
        vm.LaunchDoubleClickCommand.Execute(vm.SelectedMap);
    }
}
