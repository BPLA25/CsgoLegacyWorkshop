using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using CsgoLegacyWorkshop.Services;
using CsgoLegacyWorkshop.ViewModels;
using CsgoLegacyWorkshop.Views;

namespace CsgoLegacyWorkshop;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        MemoryGuard.Install();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var paths = new SteamPaths();
            var client = new WorkshopClient();
            var installer = new WorkshopInstaller();
            var maps = new InstalledMapService(paths);
            var archive = new LegacyArchiveService(client);
            var settings = new SettingsService();
            var favorites = new FavoritesService();
            var updates = new UpdateService();

            // Dil servisi, ViewModel'ler oluşmadan önce uygulanmalı (yerelleştirilmiş adlar için).
            Loc.Apply(settings.Current.Language);

            var viewModel = new MainViewModel(paths, client, installer, maps, archive, settings, favorites, updates);
            desktop.MainWindow = new MainWindow { DataContext = viewModel };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
