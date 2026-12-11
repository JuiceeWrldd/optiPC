using System.ComponentModel;
using System.Runtime.InteropServices;
using OptiPC.Core;

namespace OptiPC.Tweaks;

/// <summary>
/// Quita "Mejorar precisión del puntero" con SystemParametersInfo(SPI_SETMOUSE).
/// SPIF_UPDATEINIFILE lo guarda en HKCU\Control Panel\Mouse y SPIF_SENDCHANGE lo aplica
/// al momento, sin cerrar sesión.
/// </summary>
public sealed class MouseAccelerationTweak : Tweak
{
    private const string BackupKey = "SPI_MOUSE";

    private static int[] Get()
    {
        var values = new int[3];
        if (!NativeMethods.SystemParametersInfo(NativeMethods.SPI_GETMOUSE, 0, values, 0))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "SPI_GETMOUSE falló");
        return values;
    }

    private static void Set(int[] values)
    {
        if (!NativeMethods.SystemParametersInfo(NativeMethods.SPI_SETMOUSE, 0, values,
                NativeMethods.SPIF_UPDATEINIFILE | NativeMethods.SPIF_SENDCHANGE))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "SPI_SETMOUSE falló");
    }

    public override bool IsApplied() => Get()[2] == 0;

    public override void Apply()
    {
        int[] original = Get();
        BackupStore.SaveIfMissing(Id, new List<BackupEntry>
        {
            new(BackupKey, true, "spi", string.Join(",", original)),
        });

        Set(new[] { 0, 0, 0 });
        Log.Write($"[{Id}] SPI_SETMOUSE {string.Join(",", original)} -> 0,0,0");
        Log.Write($"Ajuste aplicado: {Title}");
    }

    public override void Undo()
    {
        var entry = BackupStore.Get(Id)?.FirstOrDefault(e => e.Key == BackupKey);
        if (entry?.Value == null)
        {
            Log.Write($"[{Id}] No hay respaldo; no se deshace nada.");
            return;
        }

        int[] original = entry.Value.Split(',').Select(int.Parse).ToArray();
        Set(original);
        BackupStore.Remove(Id);
        Log.Write($"[{Id}] SPI_SETMOUSE restaurado a {entry.Value}");
        Log.Write($"Ajuste deshecho: {Title}");
    }
}
