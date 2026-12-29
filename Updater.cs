using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;

namespace Kallima;

/// <summary>
/// Busca versiones nuevas en GitHub Releases, las descarga y verifica, y cambia el .exe.
/// Todo en segundo plano: el aviso aparece en el pie de la ventana, sin diálogos.
/// </summary>
internal sealed class Updater : IDisposable
{
    private const string LatestUrl = "https://api.github.com/repos/miguelacaceresrios/kallima/releases/latest";
    public const string AfterUpdateArg = "--after-update";

    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kallima", "update");

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromMinutes(5) };
    private string? _ready;

    public Updater() => _http.DefaultRequestHeaders.UserAgent.ParseAdd($"Kallima/{Current}");

    public static Version Current => Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0);

    /// <summary>
    /// Solo el .exe publicado (un solo archivo) se actualiza. Con dotnet run o dotnet build
    /// hay un Kallima.dll al lado del .exe; en el publicado no.
    /// </summary>
    public static bool IsSupported =>
        Environment.ProcessPath is { } exe &&
        !File.Exists(Path.Combine(AppContext.BaseDirectory, Path.GetFileNameWithoutExtension(exe) + ".dll"));

    /// <summary>Versión descargada y verificada, lista para instalar; null si no hay.</summary>
    public Version? ReadyVersion { get; private set; }

    /// <summary>Consulta GitHub y, si hay una versión nueva, la descarga y verifica su SHA-256.</summary>
    public async Task<Version?> CheckAsync(CancellationToken ct)
    {
        if (!IsSupported || ReadyVersion is not null)
            return ReadyVersion;

        var json = await _http.GetStringAsync(LatestUrl, ct);
        if (UpdateFeed.Parse(json, Current) is not { } info)
            return null;

        var expected = UpdateFeed.ParseHash(await _http.GetStringAsync(info.HashUrl, ct))
            ?? throw new InvalidDataException("La suma SHA-256 publicada no es válida.");

        Directory.CreateDirectory(Folder);
        var target = Path.Combine(Folder, $"Kallima-{info.Version}.exe");
        var partial = target + ".part";
        await using (var source = await _http.GetStreamAsync(info.ExeUrl, ct))
        await using (var file = File.Create(partial))
            await source.CopyToAsync(file, ct);

        string actual;
        await using (var file = File.OpenRead(partial))
            actual = Convert.ToHexStringLower(await SHA256.HashDataAsync(file, ct));
        if (actual != expected)
        {
            File.Delete(partial);
            throw new InvalidDataException("La descarga no coincide con la suma SHA-256 publicada; se descartó.");
        }

        File.Move(partial, target, overwrite: true);
        _ready = target;
        ReadyVersion = info.Version;
        return ReadyVersion;
    }

    /// <summary>
    /// Pone el .exe nuevo en el lugar del actual y lo arranca. Windows deja renombrar un .exe
    /// en uso, así que el actual pasa a .old y se borra cuando el nuevo ya está corriendo.
    /// </summary>
    public void InstallAndRestart()
    {
        var current = Environment.ProcessPath ?? throw new InvalidOperationException("No se encontró el .exe actual.");
        var ready = _ready ?? throw new InvalidOperationException("No hay ninguna versión descargada.");
        var old = current + ".old";

        File.Delete(old);
        File.Move(current, old);
        try
        {
            File.Move(ready, current);
        }
        catch
        {
            File.Move(old, current); // deja todo como estaba
            throw;
        }

        Process.Start(new ProcessStartInfo(current, $"{AfterUpdateArg} {Environment.ProcessId}") { UseShellExecute = false });
    }

    /// <summary>
    /// Al arrancar tras una actualización: espera a que cierre la versión anterior.
    /// Devuelve true si este arranque viene de una actualización (o de deshacer una).
    /// </summary>
    public static bool FinishPreviousUpdate(string[] args)
    {
        var i = Array.IndexOf(args, AfterUpdateArg);
        if (i < 0)
            return false;

        if (i + 1 < args.Length && int.TryParse(args[i + 1], out var pid))
        {
            try
            {
                using var previous = Process.GetProcessById(pid);
                previous.WaitForExit(TimeSpan.FromSeconds(15));
            }
            catch (ArgumentException)
            {
                // ya cerró
            }
        }
        return true;
    }

    /// <summary>
    /// La versión nueva lleva un rato funcionando protegida: ya no hace falta la anterior.
    /// También limpia restos de actualizaciones pasadas.
    /// </summary>
    public static void Confirm()
    {
        if (Environment.ProcessPath is not { } exe)
            return;
        TryDelete(exe + ".old");
        TryDelete(exe + ".failed");
    }

    /// <summary>
    /// La versión nueva falló al arrancar: vuelve a poner la anterior y la abre.
    /// Devuelve false si no hay versión anterior guardada.
    /// </summary>
    public static bool TryRollback()
    {
        if (Environment.ProcessPath is not { } exe || !File.Exists(exe + ".old"))
            return false;
        try
        {
            TryDelete(exe + ".failed");
            File.Move(exe, exe + ".failed"); // Windows deja renombrar un .exe en uso
            File.Move(exe + ".old", exe);
            Process.Start(new ProcessStartInfo(exe, $"{AfterUpdateArg} {Environment.ProcessId}") { UseShellExecute = false });
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    private static void TryDelete(string path)
    {
        try { File.Delete(path); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }

    public void Dispose() => _http.Dispose();
}
