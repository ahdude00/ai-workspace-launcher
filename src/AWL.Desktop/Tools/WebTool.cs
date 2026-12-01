using System.Globalization;
using System.IO;
using System.Text.Json;
using AWL.Desktop.Resources;

namespace AWL.Desktop.Tools;

internal sealed record WebTool(string Name, string DescriptionKey, Uri Url)
{
    public string Description => Strings.ResourceManager.GetString(DescriptionKey, CultureInfo.CurrentUICulture) ?? Name;

    internal static IReadOnlyList<WebTool> LoadCatalog()
    {
        using var stream = typeof(WebTool).Assembly.GetManifestResourceStream("AWL.Tools.Catalog")
            ?? throw new InvalidDataException();
        var entries = JsonSerializer.Deserialize<List<WebTool>>(stream, JsonSerializerOptions.Web)
            ?? throw new InvalidDataException();
        if (entries.Any(tool => string.IsNullOrWhiteSpace(tool.Name) || !tool.Url.IsAbsoluteUri ||
            tool.Url.Scheme != Uri.UriSchemeHttps || tool.Url.UserInfo.Length != 0))
        {
            throw new InvalidDataException();
        }
        return entries;
    }

    internal bool AllowsNavigation(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.UserInfo.Length == 0 && Url.IsBaseOf(uri);
}
