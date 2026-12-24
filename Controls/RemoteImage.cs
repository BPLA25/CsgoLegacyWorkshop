using Avalonia;
using Avalonia.Controls;
using CsgoLegacyWorkshop.Services;

namespace CsgoLegacyWorkshop.Controls;

/// <summary>Görseli URL'den eşzamansız yükleyip önbellekten gösteren Image denetimi.</summary>
public class RemoteImage : Image
{
    public static readonly StyledProperty<string?> SourceUrlProperty =
        AvaloniaProperty.Register<RemoteImage, string?>(nameof(SourceUrl));

    public string? SourceUrl
    {
        get => GetValue(SourceUrlProperty);
        set => SetValue(SourceUrlProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SourceUrlProperty)
            _ = LoadAsync(SourceUrl);
    }

    private async Task LoadAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            Source = null;
            return;
        }

        var bitmap = await ImageCache.GetAsync(url);
        if (SourceUrl == url) Source = bitmap;
    }
}
