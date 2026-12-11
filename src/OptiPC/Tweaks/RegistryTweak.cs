using System.Globalization;
using Microsoft.Win32;
using OptiPC.Core;

namespace OptiPC.Tweaks;

/// <summary>Un valor de registro que el ajuste deja en un estado concreto.</summary>
public sealed record RegistryChange(RegistryHive Hive, string Path, string Name, RegistryValueKind Kind, object Value)
{
    public string HiveName => Hive == RegistryHive.CurrentUser ? "HKCU" : "HKLM";
    public string BackupKey => $@"{HiveName}\{Path}|{Name}";
    public override string ToString() => $@"{HiveName}\{Path}\{Name}";
}

/// <summary>Ajuste que solo escribe valores de registro (vía Microsoft.Win32.Registry).</summary>
public sealed class RegistryTweak : Tweak
{
    public required IReadOnlyList<RegistryChange> Changes { get; init; }

    private static RegistryKey Root(RegistryHive hive) =>
        hive == RegistryHive.CurrentUser ? Registry.CurrentUser : Registry.LocalMachine;

    private static RegistryHive HiveFromName(string name) =>
        name == "HKCU" ? RegistryHive.CurrentUser : RegistryHive.LocalMachine;

    public override bool IsApplied() => Changes.All(c =>
    {
        using var key = Root(c.Hive).OpenSubKey(c.Path);
        object? current = key?.GetValue(c.Name);
        return current != null && Convert.ToString(current, CultureInfo.InvariantCulture)
                               == Convert.ToString(c.Value, CultureInfo.InvariantCulture);
    });

    public override void Apply()
    {
        // 1) Respaldo de los valores originales
        var backup = new List<BackupEntry>();
        foreach (var c in Changes)
        {
            using var key = Root(c.Hive).OpenSubKey(c.Path);
            object? original = key?.GetValue(c.Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (original == null)
            {
                backup.Add(new BackupEntry(c.BackupKey, false, KindName(c.Kind), null));
            }
            else
            {
                var kind = key!.GetValueKind(c.Name);
                backup.Add(new BackupEntry(c.BackupKey, true, KindName(kind),
                    Convert.ToString(original, CultureInfo.InvariantCulture)));
            }
        }
        BackupStore.SaveIfMissing(Id, backup);

        // 2) Cambio
        foreach (var c in Changes)
        {
            using var key = Root(c.Hive).CreateSubKey(c.Path, writable: true);
            key.SetValue(c.Name, c.Value, c.Kind);
            Log.Write($"[{Id}] {c} = {c.Value}");
        }
        Log.Write($"Ajuste aplicado: {Title}");
    }

    public override void Undo()
    {
        var backup = BackupStore.Get(Id);
        if (backup == null)
        {
            Log.Write($"[{Id}] No hay respaldo; no se deshace nada.");
            return;
        }

        foreach (var e in backup)
        {
            int bar = e.Key.LastIndexOf('|');
            string fullPath = e.Key[..bar];
            string name = e.Key[(bar + 1)..];
            int slash = fullPath.IndexOf('\\');
            var hive = HiveFromName(fullPath[..slash]);
            string path = fullPath[(slash + 1)..];

            if (!e.Existed)
            {
                using var key = Root(hive).OpenSubKey(path, writable: true);
                key?.DeleteValue(name, throwOnMissingValue: false);
                Log.Write($"[{Id}] {fullPath}\\{name} borrado (no existía antes)");
            }
            else
            {
                using var key = Root(hive).CreateSubKey(path, writable: true);
                if (e.Kind == "dword")
                    key.SetValue(name, int.Parse(e.Value!, CultureInfo.InvariantCulture), RegistryValueKind.DWord);
                else
                    key.SetValue(name, e.Value ?? "", RegistryValueKind.String);
                Log.Write($"[{Id}] {fullPath}\\{name} restaurado a {e.Value}");
            }
        }
        BackupStore.Remove(Id);
        Log.Write($"Ajuste deshecho: {Title}");
    }

    private static string KindName(RegistryValueKind kind) => kind switch
    {
        RegistryValueKind.DWord => "dword",
        RegistryValueKind.String => "string",
        _ => throw new NotSupportedException($"Tipo de valor no soportado todavía: {kind}"),
    };
}
