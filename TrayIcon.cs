using System.Drawing;
using Forms = System.Windows.Forms;

namespace Kallima;

/// <summary>
/// Icono en la bandeja para traer la ventana de vuelta. Sin tooltip ni menú:
/// los dibuja el shell en ventanas aparte que sí salen en la captura.
/// Clic izquierdo muestra o esconde; nada más.
/// </summary>
internal sealed class TrayIcon : IDisposable
{
    private readonly Forms.NotifyIcon _icon;

    public TrayIcon(Action toggle)
    {
        _icon = new Forms.NotifyIcon { Icon = LoadIcon(), Text = "", Visible = true };
        _icon.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                toggle();
        };
    }

    private static Icon LoadIcon()
    {
        var exe = Environment.ProcessPath;
        return (exe is not null ? Icon.ExtractAssociatedIcon(exe) : null) ?? SystemIcons.Application;
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }
}
