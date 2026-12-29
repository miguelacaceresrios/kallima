namespace Kallima;

/// <summary>Qué navegaciones se quedan dentro de un chat. Lo demás se copia, no se abre.</summary>
internal static class LinkPolicy
{
    /// <summary>Solo https y solo el dominio del chat o sus subdominios.</summary>
    public static bool StaysInside(string url, string domain) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
        (uri.Host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
         uri.Host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase));
}
