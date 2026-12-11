using System.IO;

namespace OptiPC.Core;

/// <summary>Registro legible de cada acción, en %LOCALAPPDATA%\OptiPC\log.txt.</summary>
public static class Log
{
    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OptiPC");

    public static string FilePath { get; } = Path.Combine(Folder, "log.txt");

    private static readonly object Sync = new();

    public static void Write(string message)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(Folder);
                File.AppendAllText(FilePath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Si no se puede escribir el log, la app sigue funcionando.
        }
    }
}
