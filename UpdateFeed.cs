using System.Text.Json;

namespace Kallima;

/// <summary>Una versión publicada en GitHub Releases, con su .exe y su suma SHA-256.</summary>
internal sealed record UpdateInfo(Version Version, Uri ExeUrl, Uri HashUrl);

/// <summary>Lee la respuesta de la API de GitHub (releases/latest). Sin red ni disco: se puede probar.</summary>
internal static class UpdateFeed
{
    public const string ExeName = "Kallima.exe";
    public const string HashName = "Kallima.exe.sha256";

    /// <summary>La versión publicada si es más nueva que la actual; null si no hay nada que hacer.</summary>
    public static UpdateInfo? Parse(string json, Version current)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (Bool(root, "draft") || Bool(root, "prerelease"))
            return null;
        if (!root.TryGetProperty("tag_name", out var tag) || ParseVersion(tag.GetString()) is not { } version)
            return null;
        if (Normalize(version) <= Normalize(current))
            return null;

        Uri? exe = null, hash = null;
        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
        {
            foreach (var asset in assets.EnumerateArray())
            {
                var name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
                var url = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
                if (url is null || !IsGitHubDownload(url))
                    continue;
                if (name == ExeName) exe = new Uri(url);
                else if (name == HashName) hash = new Uri(url);
            }
        }

        // Sin suma no se actualiza: no hay forma de saber si el .exe llegó entero.
        return exe is not null && hash is not null ? new UpdateInfo(version, exe, hash) : null;
    }

    /// <summary>"v0.2.0" o "0.2.0" → 0.2.0. Lo que no sea una versión, null.</summary>
    public static Version? ParseVersion(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag))
            return null;
        var text = tag.Trim().TrimStart('v', 'V');
        return Version.TryParse(text, out var v) ? v : null;
    }

    /// <summary>Primer campo del archivo .sha256 ("hash  Kallima.exe"), en minúsculas.</summary>
    public static string? ParseHash(string content)
    {
        var first = content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return first is { Length: 64 } && first.All(Uri.IsHexDigit) ? first.ToLowerInvariant() : null;
    }

    // Solo descargas de GitHub por https.
    private static bool IsGitHubDownload(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps &&
        (u.Host == "github.com" || u.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase));

    // 0.2 y 0.2.0.0 cuentan como la misma versión.
    private static Version Normalize(Version v) =>
        new(v.Major, v.Minor, Math.Max(v.Build, 0), Math.Max(v.Revision, 0));

    private static bool Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
}
