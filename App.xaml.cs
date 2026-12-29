using System.Windows;

namespace Kallima;

public partial class App : Application
{
    private const string InstanceName = @"Local\Kallima.Show";

    private EventWaitHandle? _showRequest;
    private RegisteredWaitHandle? _showWait;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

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
            MessageBox.Show($"No se pudo proteger la ventana, así que Kallima no se abre.\n\n{ex.Message}",
                "Kallima", MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
            return;
        }

        _showWait = ThreadPool.RegisterWaitForSingleObject(_showRequest,
            (_, _) => Dispatcher.BeginInvoke(window.Reveal), null, Timeout.Infinite, false);
        window.Reveal();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _showWait?.Unregister(null);
        _showRequest?.Dispose();
        base.OnExit(e);
    }
}
