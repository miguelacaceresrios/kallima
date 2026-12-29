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

    // Menús de <select>, selectores de fecha y color, y la imagen al arrastrar: Edge los dibuja
    // en ventanas propias que Kallima no protege. El <select> se reemplaza por una lista dentro
    // de la página; los selectores se bloquean; la imagen de arrastre se vuelve transparente.
    private const string BlockNativePopups = """
        (() => {
            let open = null;
            const close = () => { open?.remove(); open = null; };

            document.addEventListener('mousedown', e => {
                if (open && open.contains(e.target)) return;
                close();
                const select = e.target instanceof Element ? e.target.closest('select') : null;
                if (!select || select.disabled || select.multiple) return;

                e.preventDefault();
                select.focus();
                const r = select.getBoundingClientRect();
                const list = document.createElement('div');
                list.style.cssText = `position:fixed;left:${r.left}px;top:${r.bottom}px;min-width:${r.width}px;` +
                    'max-height:240px;overflow:auto;z-index:2147483647;background:#1D1712;color:#EFE4D2;' +
                    'border:1px solid #3A2D21;font:13px "Segoe UI",sans-serif';
                [...select.options].forEach((option, index) => {
                    const item = document.createElement('div');
                    item.textContent = option.text;
                    item.style.cssText = 'padding:4px 8px;cursor:default' +
                        (option.disabled ? ';opacity:.4' : '') +
                        (index === select.selectedIndex ? ';background:#3A2D21' : '');
                    item.addEventListener('mousedown', ev => {
                        ev.preventDefault();
                        if (option.disabled) return;
                        select.selectedIndex = index;
                        select.dispatchEvent(new Event('input', { bubbles: true }));
                        select.dispatchEvent(new Event('change', { bubbles: true }));
                        close();
                    });
                    list.append(item);
                });
                document.documentElement.append(list);
                open = list;
            }, true);

            document.addEventListener('keydown', e => {
                if (e.key === 'Escape') close();
                // Atajos que abren el menú nativo del <select>
                if (e.target instanceof HTMLSelectElement &&
                    ((e.altKey && (e.key === 'ArrowDown' || e.key === 'ArrowUp')) ||
                     e.key === 'F4' || e.key === ' ' || e.key === 'Enter'))
                    e.preventDefault();
            }, true);

            const pickers = /^(date|time|datetime-local|month|week|color)$/;
            for (const type of ['click', 'mousedown', 'keydown'])
                document.addEventListener(type, e => {
                    if (e.target instanceof HTMLInputElement && pickers.test(e.target.type) &&
                        (type !== 'keydown' || e.key === ' ' || e.key === 'Enter'))
                        e.preventDefault();
                }, true);

            const blank = new Image();
            blank.src = 'data:image/gif;base64,R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7';
            document.addEventListener('dragstart', e => e.dataTransfer?.setDragImage(blank, 0, 0), true);
        })();
        """;

    private bool _started;

    public WebView2 Control { get; } = new()
    {
        Visibility = Visibility.Collapsed,
        // Café en vez del blanco de Edge mientras carga la página
        DefaultBackgroundColor = System.Drawing.Color.FromArgb(0x1D, 0x17, 0x12),
    };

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
            await core.AddScriptToExecuteOnDocumentCreatedAsync(BlockNativePopups);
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
