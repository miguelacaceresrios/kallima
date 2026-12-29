using System.IO;

namespace Kallima;

/// <summary>
/// Errores que no se pueden mostrar en pantalla sin una ventana extra (saldría en la captura).
/// Se guardan aquí y se muestran en el pie la próxima vez que Kallima abra protegida.
/// </summary>
internal static class ErrorLog
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Kallima", "error.log");

    public static void Write(string message)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, $"{DateTime.Now:yyyy-MM-dd HH:mm} {message}");
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    /// <summary>Devuelve el último error guardado y lo borra; null si no hay.</summary>
    public static string? Take()
    {
        try
        {
            if (!File.Exists(FilePath))
                return null;
            var text = File.ReadAllText(FilePath).Trim();
            File.Delete(FilePath);
            return text.Length > 0 ? text : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
