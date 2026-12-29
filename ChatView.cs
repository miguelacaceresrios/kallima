using System.Windows;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Kallima;

/// <summary>
/// Un chat web. Apaga todo lo que Edge dibuja en ventanas de su propio proceso
/// (menús, tooltips, avisos): Kallima no puede protegerlas y saldrían en la transmisión.
/// </summary>
internal sealed class ChatView(Uri home, string domain)
{
    // El tooltip nativo de "title" es una ventana aparte; WhatsApp lo usa con nombres y mensajes.
    private const string RemoveTooltips = """
        document.addEventListener('mouseover', e => {
            for (let n = e.target; n instanceof Element; n = n.parentElement)
                n.removeAttribute('title');
        }, true);
        """;

    private bool _started;

    public WebView2 Control { get; } = new() { Visibility = Visibility.Collapsed };

    public event Action<string>? Notice;

    public async Task StartAsync(Task<CoreWebView2Environment> environment)
    {
        if (_started)
            return;
        _started = true;

        try
        {
            await Control.EnsureCoreWebView2Async(await environment);
            var core = Control.CoreWebView2;

            var settings = core.Settings;
            settings.AreDefaultContextMenusEnabled = false;
            settings.AreDefaultScriptDialogsEnabled = false;
            settings.AreBrowserAcceleratorKeysEnabled = false;
            settings.AreDevToolsEnabled = false;
            settings.IsStatusBarEnabled = false;
            settings.IsGeneralAutofillEnabled = false;
            settings.IsPasswordAutosaveEnabled = false;

            core.PermissionRequested += OnPermissionRequested;
            core.NewWindowRequested += OnNewWindowRequested;
            core.NavigationStarting += OnNavigationStarting;
            core.DownloadStarting += OnDownloadStarting;

            await core.AddScriptToExecuteOnDocumentCreatedAsync(RemoveTooltips);
            core.Navigate(home.AbsoluteUri);
        }
        catch
        {
            _started = false;
            throw;
        }
    }

    // Se responde siempre aquí; si no, Edge abre su propio aviso.
    private static void OnPermissionRequested(object? sender, CoreWebView2PermissionRequestedEventArgs e)
    {
        e.State = e.PermissionKind == CoreWebView2PermissionKind.ClipboardRead
            ? CoreWebView2PermissionState.Allow
            : CoreWebView2PermissionState.Deny;
        e.Handled = true;
    }

    // Abrir el navegador mostraría el enlace a todos; se copia para abrirlo después.
    private void OnNewWindowRequested(object? sender, CoreWebView2NewWindowRequestedEventArgs e)
    {
        e.Handled = true;
        CopyLink(e.Uri);
    }

    private void OnNavigationStarting(object? sender, CoreWebView2NavigationStartingEventArgs e)
    {
        if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps &&
            (uri.Host == domain || uri.Host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase)))
            return;

        e.Cancel = true;
        CopyLink(e.Uri);
    }

    private void OnDownloadStarting(object? sender, CoreWebView2DownloadStartingEventArgs e)
    {
        e.Handled = true; // sin la ventanita de descargas
        Notice?.Invoke("Descargando en tu carpeta de descargas");
    }

    private void CopyLink(string link)
    {
        try
        {
            Clipboard.SetText(link);
            Notice?.Invoke("Enlace copiado, no se abrió");
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            Notice?.Invoke("No se pudo copiar el enlace");
        }
    }
}
