using Kallima;
using Xunit;

namespace Kallima.Tests;

public class UpdateFeedTests
{
    private static readonly Version Current = new(0, 1, 0);

    private static string Release(string tag, bool draft = false, bool pre = false, bool withHash = true,
        string host = "https://github.com") => $$"""
        {
          "tag_name": "{{tag}}", "draft": {{(draft ? "true" : "false")}}, "prerelease": {{(pre ? "true" : "false")}},
          "assets": [
            { "name": "Kallima.exe", "browser_download_url": "{{host}}/u/kallima/releases/download/{{tag}}/Kallima.exe" }
            {{(withHash ? $$""", { "name": "Kallima.exe.sha256", "browser_download_url": "{{host}}/u/kallima/releases/download/{{tag}}/Kallima.exe.sha256" }""" : "")}}
          ]
        }
        """;

    [Fact]
    public void Ofrece_una_version_mas_nueva()
    {
        var info = UpdateFeed.Parse(Release("v0.2.0"), Current);
        Assert.NotNull(info);
        Assert.Equal(new Version(0, 2, 0), info.Version);
        Assert.EndsWith("/Kallima.exe", info.ExeUrl.AbsoluteUri);
        Assert.EndsWith("/Kallima.exe.sha256", info.HashUrl.AbsoluteUri);
    }

    [Theory]
    [InlineData("v0.1.0")]   // la misma
    [InlineData("0.1")]      // la misma, escrita corta
    [InlineData("v0.0.9")]   // más vieja
    [InlineData("nightly")]  // no es una versión
    public void No_ofrece_nada_si_no_es_mas_nueva(string tag) =>
        Assert.Null(UpdateFeed.Parse(Release(tag), Current));

    [Fact]
    public void Ignora_borradores_y_prereleases()
    {
        Assert.Null(UpdateFeed.Parse(Release("v0.2.0", draft: true), Current));
        Assert.Null(UpdateFeed.Parse(Release("v0.2.0", pre: true), Current));
    }

    [Fact]
    public void Sin_suma_sha256_no_actualiza() =>
        Assert.Null(UpdateFeed.Parse(Release("v0.2.0", withHash: false), Current));

    [Theory]
    [InlineData("http://github.com")]          // sin https
    [InlineData("https://evil-github.com")]    // otro sitio
    public void Solo_descarga_de_GitHub_por_https(string host) =>
        Assert.Null(UpdateFeed.Parse(Release("v0.2.0", host: host), Current));

    [Fact]
    public void Lee_la_suma_del_archivo_sha256()
    {
        var hash = new string('A', 64);
        Assert.Equal(new string('a', 64), UpdateFeed.ParseHash($"{hash}  Kallima.exe\n"));
        Assert.Null(UpdateFeed.ParseHash("no-es-una-suma Kallima.exe"));
        Assert.Null(UpdateFeed.ParseHash(""));
    }
}
