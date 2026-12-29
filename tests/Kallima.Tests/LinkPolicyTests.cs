using Kallima;
using Xunit;

namespace Kallima.Tests;

public class LinkPolicyTests
{
    [Theory]
    [InlineData("https://discord.com/app")]
    [InlineData("https://discord.com/channels/1/2")]
    [InlineData("https://canary.discord.com/app")]
    [InlineData("https://DISCORD.com/login")]
    public void Se_queda_dentro_del_chat(string url) =>
        Assert.True(LinkPolicy.StaysInside(url, "discord.com"));

    [Theory]
    [InlineData("http://discord.com/app")]                 // sin https
    [InlineData("https://evil-discord.com/")]               // termina igual, pero no es subdominio
    [InlineData("https://discord.com.evil.net/")]           // el dominio como prefijo
    [InlineData("https://evil.net/?r=discord.com")]         // en la consulta
    [InlineData("https://evil.net/#discord.com")]           // en el fragmento
    [InlineData("https://discord.com@evil.net/")]           // como usuario
    [InlineData("https://youtube.com/watch?v=1")]
    [InlineData("javascript:alert(1)")]
    [InlineData("about:blank")]
    [InlineData("no es una url")]
    public void Se_copia_y_no_se_abre(string url) =>
        Assert.False(LinkPolicy.StaysInside(url, "discord.com"));

    [Fact]
    public void WhatsApp_acepta_su_dominio_y_no_el_de_Discord()
    {
        Assert.True(LinkPolicy.StaysInside("https://web.whatsapp.com/", "whatsapp.com"));
        Assert.False(LinkPolicy.StaysInside("https://discord.com/app", "whatsapp.com"));
    }
}
