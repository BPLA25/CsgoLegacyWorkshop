using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CsgoLegacyWorkshop.Models;
using CsgoLegacyWorkshop.Services;

namespace CsgoLegacyWorkshop.ViewModels;

/// <summary>Haritalarım sayfası: Legacy maps klasöründeki .bsp'ler, oyunda açma, silme.</summary>
public partial class InstalledViewModel : ObservableObject
{
    private readonly InstalledMapService _maps;
    private readonly SteamPaths _paths;
    private readonly Action<string> _status;

    public ObservableCollection<InstalledMap> Maps { get; } = new();

    [ObservableProperty] private InstalledMap? _selectedMap;
    [ObservableProperty] private string _mapsFolderText = "";
    [ObservableProperty] private string _filterText = "";
    [ObservableProperty] private string _summaryText = "";

    /// <summary>Alt eylem çubuğu yalnızca harita seçiliyken görünür (seçilince yukarı kayar).</summary>
    public bool HasSelection => SelectedMap is not null;

    partial void OnSelectedMapChanged(InstalledMap? value) => OnPropertyChanged(nameof(HasSelection));

    public InstalledViewModel(InstalledMapService maps, SteamPaths paths, Action<string> status)
    {
        _maps = maps;
        _paths = paths;
        _status = status;
        MapsFolderText = paths.MapsFolder ?? Loc.T("folderNotFound");
    }

    /// <summary>Dil değişince liste satırlarını (kaynak metinleri) ve özeti yeniler.</summary>
    public void RefreshLocalization()
    {
        MapsFolderText = _paths.MapsFolder ?? Loc.T("folderNotFound");
        Refresh();
    }

    [RelayCommand]
    private void OpenFolder()
    {
        var folder = _paths.MapsFolder;
        if (string.IsNullOrEmpty(folder) || !System.IO.Directory.Exists(folder))
        {
            _status(Loc.T("folderNotFound"));
            return;
        }

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
            _status(Loc.T("folderOpened"));
        }
        catch (Exception ex)
        {
            _status(Loc.F("folderOpenError", ex.Message));
        }
    }

    [RelayCommand]
    private void LaunchDoubleClick(InstalledMap? map)
    {
        if (map is null) return;
        SelectedMap = map;
        LaunchSelected();
    }

    [RelayCommand]
    public void Refresh()
    {
        var selected = SelectedMap?.MapName;
        Maps.Clear();

        var all = _maps.GetInstalledMaps();
        var query = FilterText?.Trim() ?? "";
        foreach (var map in all.Where(m => query.Length == 0 ||
                                            m.MapName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                            m.Title.Contains(query, StringComparison.OrdinalIgnoreCase)))
            Maps.Add(map);

        SummaryText = Loc.F("installedSummary", all.Count, all.Count(m => m.InstalledByApp));

        if (selected is not null)
            SelectedMap = Maps.FirstOrDefault(m => m.MapName == selected);
    }

    partial void OnFilterTextChanged(string value) => Refresh();

    [RelayCommand]
    private void LaunchSelected()
    {
        var map = SelectedMap;
        if (map is null)
        {
            _status(Loc.T("installedSelectHint"));
            return;
        }

        var (_, message) = _maps.LaunchMap(map);
        _status(message);
    }

    [RelayCommand]
    private async Task CopyCommandAsync()
    {
        var map = SelectedMap;
        if (map is null) return;

        var window = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        var clipboard = window?.Clipboard;
        if (clipboard is null) return;

        var command = $"map {map.MapName}";
        await clipboard.SetTextAsync(command);
        _status(Loc.F("cmdCopied", command));
    }

    [RelayCommand]
    private void DeleteSelected()
    {
        var map = SelectedMap;
        if (map is null) return;

        if (_maps.DeleteMap(map))
        {
            _status(Loc.F("mapDeleted", map.MapName));
            Refresh();
        }
        else
        {
            _status(Loc.F("mapDeleteFailed", map.MapName));
        }
    }
}
