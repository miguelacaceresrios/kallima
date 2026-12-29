using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace Kallima;

public partial class MainWindow : Window
{
    private static readonly Color ProbeColor = Color.FromRgb(0x12, 0xD6, 0x9A);

    private readonly ChatView _discord = new(new Uri("https://discord.com/app"), "discord.com");
    private readonly ChatView _whatsApp = new(new Uri("https://web.whatsapp.com/"), "whatsapp.com");
    private readonly DispatcherTimer _watchdog = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer _noticeTimer = new() { Interval = TimeSpan.FromSeconds(4) };
    private readonly DispatcherTimer _updateTimer = new() { Interval = TimeSpan.FromSeconds(10) };
    private readonly Updater _updater = new();

    private Task<CoreWebView2Environment>? _environment;
    private ChatView? _current;
    private IntPtr _hwnd;
    private string _hint = "";

    public MainWindow()
    {
        InitializeComponent();
        ProbePanel.Background = new SolidColorBrush(ProbeColor);

        foreach (var chat in new[] { _discord, _whatsApp })
        {
            chat.Notice += ShowNotice;
            Chats.Children.Add(chat.Control);
        }

        _watchdog.Tick += (_, _) => { if (IsVisible) EnsureProtected(); };
        _noticeTimer.Tick += (_, _) => { _noticeTimer.Stop(); Footer.Text = _hint; };

        // Primera revisión a los 10 s, luego cada 6 h. Solo en el .exe publicado.
        _updateTimer.Tick += async (_, _) =>
        {
            _updateTimer.Interval = TimeSpan.FromHours(6);
            await CheckForUpdateAsync();
        };
        if (Updater.IsSupported)
            _updateTimer.Start();
    }

    /// <summary>Crea la ventana nativa sin mostrarla y la excluye de la captura.</summary>
    public void Protect()
    {
        _hwnd = new WindowInteropHelper(this).EnsureHandle();
        CaptureShield.Apply(_hwnd);
        WindowInterop.HideFromSwitcher(_hwnd);
        WindowInterop.RoundCorners(_hwnd);
        HwndSource.FromHwnd(_hwnd)!.AddHook(OnWindowMessage);

        _hint = WindowInterop.RegisterToggle(_hwnd)
            ? "No sale en la transmisión. Ctrl+Alt+K o el ícono de la bandeja la esconden y la traen de vuelta."
            : "No sale en la transmisión. Ctrl+Alt+K está ocupado por otra app: usa el ícono de la bandeja.";
        Footer.Text = _hint;
        if (ErrorLog.Take() is { } previous)
        {
            _hint = $"La vez anterior: {previous}";
            Footer.Text = _hint;
        }
        _watchdog.Start();
    }

    public async void Reveal()
    {
        if (!EnsureProtected())
            return;

        Show();
        Activate();
        if (_current is null)
        {
            DiscordTab.IsChecked = true;
            await OpenAsync(_discord);
        }
        else
        {
            _current.Control.Focus();
        }
    }

    // Si Windows pierde la protección y no se puede recuperar, la ventana se esconde.
    private bool EnsureProtected()
    {
        if (CaptureShield.IsActive(_hwnd))
            return true;

        Hide();
        try
        {
            CaptureShield.Apply(_hwnd);
            ShowNotice("La protección se cayó y se volvió a activar");
        }
        catch (Exception ex)
        {
            // Ya está escondida; sin MessageBox, que sería una ventana sin proteger.
            _watchdog.Stop();
            // Si es una versión recién instalada, vuelve a la anterior en vez de solo cerrar.
            if (!((App)Application.Current).RollBackIfUnconfirmed($"La versión nueva perdió la protección: {ex.Message}"))
            {
                ErrorLog.Write($"Se perdió la protección y Kallima se cerró: {ex.Message}");
                Close();
            }
            return false;
        }
        Show();
        return true;
    }

    private async Task OpenAsync(ChatView chat)
    {
        CloseProbe();
        _current = chat;
        LoadingText.Text = chat == _discord ? "Cargando Discord…" : "Cargando WhatsApp…";
        _discord.Control.Visibility = chat == _discord ? Visibility.Visible : Visibility.Collapsed;
        _whatsApp.Control.Visibility = chat == _whatsApp ? Visibility.Visible : Visibility.Collapsed;

        try
        {
            _environment ??= CoreWebView2Environment.CreateAsync(null, Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kallima", "WebView2"));
            await chat.StartAsync(_environment);
            if (_current == chat && IsVisible)
                chat.Control.Focus();
        }
        catch (WebView2RuntimeNotFoundException)
        {
            _environment = null;
            _hint = "Falta WebView2 Runtime. Instálalo desde la página de Microsoft y abre Kallima otra vez.";
            Footer.Text = _hint;
        }
        catch (Exception ex)
        {
            _environment = null;
            _hint = $"No se pudo abrir el chat: {ex.Message}";
            Footer.Text = _hint;
        }
    }

    private async void OnTab(object sender, RoutedEventArgs e) =>
        await OpenAsync(sender == WhatsAppTab ? _whatsApp : _discord);

    private async void OnProbe(object sender, RoutedEventArgs e)
    {
        ProbeButton.IsEnabled = false;
        try
        {
            Chats.Visibility = Visibility.Collapsed;
            ProbeResult.Visibility = Visibility.Collapsed;
            ProbePanel.Visibility = Visibility.Visible;
            await Task.Delay(400); // deja que el color llegue a la pantalla

            // Dos métodos: el clásico (BitBlt) y el que usan Discord y OBS (Windows.Graphics.Capture).
            // Solo se da por oculta si en ninguno aparece el color de prueba.
            var classic = CaptureProbe.Capture(_hwnd);
            var modern = await ModernCaptureProbe.CaptureAsync(_hwnd);
            var classicHidden = CaptureProbe.Coverage(classic, ProbeColor) < 0.01;
            var modernHidden = CaptureProbe.Coverage(modern, ProbeColor) < 0.01;
            var hidden = classicHidden && modernHidden;

            ProbeImage.Source = modern;
            ProbeTitle.Text = hidden ? "No apareces en la captura" : "Cuidado: esta ventana sí se ve";
            ProbeTitle.Foreground = (Brush)FindResource(hidden ? "Paper" : "WingOrange");
            ProbeDetail.Text = hidden
                ? "Esto es lo que vería Discord u OBS en el lugar de Kallima. Haz también una prueba real con el programa que usas para transmitir."
                : $"Se ve con {(modernHidden ? "" : "la captura moderna (Discord, OBS)")}{(!modernHidden && !classicHidden ? " y " : "")}{(classicHidden ? "" : "la captura clásica")}. No abras chats mientras transmites.";
        }
        catch (Exception ex)
        {
            ProbeImage.Source = null;
            ProbeTitle.Text = "La prueba no se pudo hacer";
            ProbeTitle.Foreground = (Brush)FindResource("WingOrange");
            ProbeDetail.Text = ex.Message;
        }
        finally
        {
            ProbeResult.Visibility = Visibility.Visible;
            ProbeButton.IsEnabled = true;
        }
    }

    private async Task CheckForUpdateAsync()
    {
        try
        {
            if (await _updater.CheckAsync(CancellationToken.None) is { } version)
            {
                _updateTimer.Stop();
                UpdateLabel.Text = $"Actualizar a {version.ToString(3)}";
                UpdateButton.Visibility = Visibility.Visible;
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException
                                       or InvalidDataException or System.Text.Json.JsonException)
        {
            // Sin red o GitHub no responde: se reintenta en la próxima vuelta.
            if (ex is InvalidDataException)
                ShowNotice(ex.Message);
        }
    }

    private void OnUpdate(object sender, RoutedEventArgs e)
    {
        try
        {
            _updater.InstallAndRestart();
            Close();
        }
        catch (Exception ex)
        {
            ShowNotice($"No se pudo actualizar: {ex.Message}");
        }
    }

    private void OnProbeBack(object sender, RoutedEventArgs e)
    {
        CloseProbe();
        _current?.Control.Focus();
    }

    private void CloseProbe()
    {
        ProbePanel.Visibility = Visibility.Collapsed;
        Chats.Visibility = Visibility.Visible;
    }

    private void ShowNotice(string text)
    {
        Footer.Text = text;
        _noticeTimer.Stop();
        _noticeTimer.Start();
    }

    private void OnHeaderDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void OnHide(object sender, RoutedEventArgs e) => Hide();

    // Los atajos del navegador (F5, Ctrl+R) están apagados: este es el único modo de recargar.
    private void OnReload(object sender, RoutedEventArgs e)
    {
        CloseProbe();
        _current?.Control.CoreWebView2?.Reload();
    }

    private void OnClose(object sender, RoutedEventArgs e) => Close();

    private IntPtr OnWindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WindowInterop.WmHotkey && wParam.ToInt32() == WindowInterop.HotkeyId)
        {
            handled = true;
            Toggle();
        }
        return IntPtr.Zero;
    }

    /// <summary>Esconde o muestra la ventana (atajo e ícono de la bandeja).</summary>
    public void Toggle()
    {
        if (IsVisible)
            Hide();
        else
            Reveal();
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        // No está en la barra de tareas: minimizada quedaría perdida.
        if (WindowState == WindowState.Minimized)
            Hide();
        if (WindowState != WindowState.Normal)
            WindowState = WindowState.Normal;
    }

    protected override void OnClosed(EventArgs e)
    {
        _watchdog.Stop();
        _noticeTimer.Stop();
        _updateTimer.Stop();
        _updater.Dispose();
        WindowInterop.UnregisterToggle(_hwnd);
        _discord.Control.Dispose();
        _whatsApp.Control.Dispose();
        base.OnClosed(e);
    }
}
