using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using CsgoLegacyWorkshop.Models;
using CsgoLegacyWorkshop.ViewModels;

namespace CsgoLegacyWorkshop.Views;

public partial class WorkshopView : UserControl
{
    private WorkshopViewModel? _vm;
    private double _lastX = double.NaN;
    private double _lastWidth = double.NaN;

    public WorkshopView()
    {
        InitializeComponent();
        SearchBox.GotFocus += (_, _) => SearchBox.SelectAll();

        // Sekme altındaki gösterge: sekmeler yeniden yerleştiğinde ve kategori değiştiğinde güncellenir.
        CategoryTabs.LayoutUpdated += (_, _) => UpdateTabIndicator();
        AttachedToVisualTree += (_, _) => HookViewModel();
        DetachedFromVisualTree += (_, _) => UnhookViewModel();
        DataContextChanged += (_, _) => HookViewModel();
    }

    private void HookViewModel()
    {
        UnhookViewModel();
        _vm = DataContext as WorkshopViewModel;
        if (_vm is not null) _vm.PropertyChanged += OnViewModelPropertyChanged;
        UpdateTabIndicator();
    }

    private void UnhookViewModel()
    {
        if (_vm is not null) _vm.PropertyChanged -= OnViewModelPropertyChanged;
        _vm = null;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(WorkshopViewModel.SelectedCategory)
            or nameof(WorkshopViewModel.IsCategoryAll)
            or nameof(WorkshopViewModel.IsCategoryLegacy)
            or nameof(WorkshopViewModel.IsCategoryCs2)
            or nameof(WorkshopViewModel.IsCategoryFav)
            or nameof(WorkshopViewModel.CategoryLegacyText)
            or nameof(WorkshopViewModel.CategoryFavText))
        {
            UpdateTabIndicator();
        }
    }

    /// <summary>
    /// Seçili sekmenin altına, o sekmenin genişliğine ve konumuna göre yumuşakça kayan çizgiyi yerleştirir.
    /// Genişlik ve konum değişimleri XAML'deki Transitions ile animasyonlu geçer.
    /// </summary>
    private void UpdateTabIndicator()
    {
        var active = new[] { TabAll, TabLegacy, TabCs2, TabFav }
            .FirstOrDefault(b => b.Classes.Contains("active"));
        if (active is null || active.Bounds.Width <= 0.5) return;

        var x = active.Bounds.X;
        var width = active.Bounds.Width;

        if (Math.Abs(x - _lastX) < 0.4 && Math.Abs(width - _lastWidth) < 0.4) return;
        _lastX = x;
        _lastWidth = width;

        TabIndicator.Width = width;
        TabIndicator.RenderTransform = TransformOperations.Parse(
            string.Create(CultureInfo.InvariantCulture, $"translateX({x:0.##}px)"));
    }

    /// <summary>Enter'a basınca aramayı baştan (1. sayfadan) başlatır.</summary>
    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        if (DataContext is not WorkshopViewModel vm) return;

        vm.SearchFromFirstPageCommand.Execute(null);
        e.Handled = true;
    }

    private static WorkshopItem? ItemFromMenu(object? sender) =>
        (sender as MenuItem)?.DataContext as WorkshopItem ?? (sender as MenuItem)?.CommandParameter as WorkshopItem;

    private void OnContextToggleFav(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not WorkshopViewModel vm) return;
        var item = ItemFromMenu(sender);
        if (item is null) return;

        vm.ToggleFavoriteCommand.Execute(item);
    }

    private void OnContextToggleQueue(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not WorkshopViewModel vm) return;
        var item = ItemFromMenu(sender);
        if (item is null) return;

        vm.ToggleQueueCommand.Execute(item);
    }

    private void OnContextOpenSteam(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not WorkshopViewModel vm) return;
        var item = ItemFromMenu(sender);
        if (item is null) return;

        vm.SelectedItem = item;
        vm.OpenInSteamCommand.Execute(null);
    }

    private async void OnContextCopyId(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not WorkshopViewModel vm) return;
        var item = ItemFromMenu(sender);
        if (item is null) return;

        vm.SelectedItem = item;
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null) return;

        await clipboard.SetTextAsync(item.Id);
        vm.ReportStatus($"{item.Id} ✓");
    }
}
