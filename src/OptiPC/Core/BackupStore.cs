using System.IO;
using System.Text.Json;

namespace OptiPC.Core;

/// <summary>Valor original de algo que OptiPC va a cambiar.</summary>
/// <param name="Key">Qué se cambió, p. ej. "HKCU\Software\...|Enabled" o "SPI_MOUSE".</param>
/// <param name="Existed">false si el valor no existía (al deshacer se borra).</param>
/// <param name="Kind">"dword", "string" o "spi".</param>
/// <param name="Value">Valor original como texto.</param>
public sealed record BackupEntry(string Key, bool Existed, string Kind, string? Value);

/// <summary>
/// Guarda los valores originales en %LOCALAPPDATA%\OptiPC\backup.json antes de tocar nada.
/// Si un ajuste ya tiene respaldo, NO se sobrescribe: así el original verdadero no se pierde
/// aunque se pulse "Aplicar" dos veces.
/// </summary>
public static class BackupStore
{
    public static string FilePath { get; } = Path.Combine(Log.Folder, "backup.json");

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private static Dictionary<string, List<BackupEntry>> Load()
    {
        if (!File.Exists(FilePath)) return new();
        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, List<BackupEntry>>>(File.ReadAllText(FilePath)) ?? new();
        }
        catch (Exception ex)
        {
            Log.Write($"No se pudo leer el respaldo ({ex.Message}). Se renombra y se empieza uno nuevo.");
            File.Move(FilePath, FilePath + $".danado-{DateTime.Now:yyyyMMddHHmmss}");
            return new();
        }
    }

    private static void Save(Dictionary<string, List<BackupEntry>> data)
    {
        Directory.CreateDirectory(Log.Folder);
        string tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(data, JsonOptions));
        File.Move(tmp, FilePath, overwrite: true);
    }

    public static bool Has(string tweakId) => Load().ContainsKey(tweakId);

    /// <summary>Guarda el respaldo solo si ese ajuste todavía no tiene uno.</summary>
    public static void SaveIfMissing(string tweakId, List<BackupEntry> entries)
    {
        var data = Load();
        if (data.ContainsKey(tweakId)) return;
        data[tweakId] = entries;
        Save(data);
        Log.Write($"Respaldo guardado para '{tweakId}': " +
                  string.Join("; ", entries.Select(e => $"{e.Key} = {(e.Existed ? e.Value : "(no existía)")}")));
    }

    public static List<BackupEntry>? Get(string tweakId) =>
        Load().TryGetValue(tweakId, out var entries) ? entries : null;

    public static void Remove(string tweakId)
    {
        var data = Load();
        if (data.Remove(tweakId)) Save(data);
    }
}
