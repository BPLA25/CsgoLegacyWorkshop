namespace CsgoLegacyWorkshop.Models;

/// <summary>
/// Harita araması için normalleştirme yardımcıları: Türkçe karakterleri sadeleştirir
/// (ı→i, ş→s, ğ→g, ü→u, ö→o, ç→c), küçük harfe çevirir ve sorguyu kelimelere ayırır.
/// Çok kelimeli aramada her kelimenin başlık veya açıklamada geçmesi gerekir.
/// </summary>
public static class SearchQuery
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrEmpty(text)) return "";

        var sb = new System.Text.StringBuilder(text.Length);
        foreach (var ch in text)
        {
            switch (ch)
            {
                case 'ı':
                case 'İ':
                case 'I':
                case 'i':
                    sb.Append('i');
                    break;
                case 'ş':
                case 'Ş':
                    sb.Append('s');
                    break;
                case 'ğ':
                case 'Ğ':
                    sb.Append('g');
                    break;
                case 'ü':
                case 'Ü':
                    sb.Append('u');
                    break;
                case 'ö':
                case 'Ö':
                    sb.Append('o');
                    break;
                case 'ç':
                case 'Ç':
                    sb.Append('c');
                    break;
                default:
                    sb.Append(char.ToLowerInvariant(ch));
                    break;
            }
        }

        return sb.ToString();
    }

    public static List<string> Tokenize(string? query) =>
        Normalize(query).Split(new[] { ' ', '\t', ',', ';', '|' }, StringSplitOptions.RemoveEmptyEntries).ToList();

    public static bool Matches(WorkshopItem item, IReadOnlyList<string> tokens)
    {
        if (tokens.Count == 0) return true;

        var title = item.SearchTitle;
        var description = item.SearchDescription;

        foreach (var token in tokens)
        {
            if (!title.Contains(token, StringComparison.Ordinal) &&
                !description.Contains(token, StringComparison.Ordinal))
                return false;
        }

        return true;
    }
}
