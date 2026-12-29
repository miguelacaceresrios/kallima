using System.Windows;

namespace Kallima;

public partial class App : Application
{
    private const string InstanceName = @"Local\Kallima.Show";

    private EventWaitHandle? _showRequest;
    private RegisteredWaitHandle? _showWait;
    private TrayIcon? _tray;

    // Tras actualizarse, la versión anterior se guarda hasta que esta lleve 30 s protegida.
    private static readonly TimeSpan UpdateProbation = TimeSpan.FromSeconds(30);
    private bool _justUpdated;
    private bool _updateConfirmed;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Tras actualizarse: espera a que la versión anterior cierre antes de pedir la instancia única.
        _justUpdated = Updater.FinishPreviousUpdate(e.Args);
        DispatcherUnhandledException += (_, args) =>
        {
            if (RollBackIfUnconfirmed($"Error al arrancar la versión nueva: {args.Exception.Message}"))
                args.Handled = true;
        };

        // Abrir el .exe otra vez solo vuelve a mostrar la ventana que ya existe.
        _showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName, out var isFirst);
        if (!isFirst)
        {
            _showRequest.Set();
            Shutdown();
            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        try
        {
            window.Protect(); // antes de mostrarla: nunca hay un instante sin protección
        }
        catch (Exception ex)
        {
            // Sin MessageBox: sería una ventana sin proteger. El motivo queda en error.log.
            if (!RollBackIfUnconfirmed($"La versión nueva no pudo proteger la ventana: {ex.Message}"))
            {
                ErrorLog.Write($"No se pudo proteger la ventana, así que Kallima no se abrió: {ex.Message}");
                Shutdown(1);
            }
            return;
        }

        _tray = new TrayIcon(window.Toggle);
        _showWait = ThreadPool.RegisterWaitForSingleObject(_showRequest,
            (_, _) => Dispatcher.BeginInvoke(window.Reveal), null, Timeout.Infinite, false);
        window.Reveal();

        if (_justUpdated)
        {
            var probation = new System.Windows.Threading.DispatcherTimer { Interval = UpdateProbation };
            probation.Tick += (_, _) =>
            {
                probation.Stop();
                _updateConfirmed = true;
                Updater.Confirm();
            };
            probation.Start();
        }
        else
        {
            Updater.Confirm(); // restos de actualizaciones anteriores
        }
    }

    /// <summary>
    /// Si esta versión acaba de instalarse y todavía no se confirmó, vuelve a la anterior.
    /// Devuelve true si deshizo la actualización (y la app se está cerrando).
    /// </summary>
    public bool RollBackIfUnconfirmed(string reason)
    {
        if (!_justUpdated || _updateConfirmed || !Updater.TryRollback())
            return false;

        ErrorLog.Write($"{reason}. Se volvió a la versión anterior.");
        Shutdown(1);
        return true;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _tray?.Dispose();
        _showWait?.Unregister(null);
        _showRequest?.Dispose();
        base.OnExit(e);
    }
}
