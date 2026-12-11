using System.Runtime.InteropServices;

namespace OptiPC.Core;

/// <summary>
/// Llamadas directas a APIs de Windows, declaradas en tiempo de compilación
/// (nada de Add-Type ni código generado en tiempo de ejecución).
/// </summary>
internal static class NativeMethods
{
    // ---- Memoria (kernel32) ----

    [StructLayout(LayoutKind.Sequential)]
    internal struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    // ---- Parámetros del sistema (user32) ----

    internal const uint SPI_GETMOUSE = 0x0003;
    internal const uint SPI_SETMOUSE = 0x0004;
    internal const uint SPIF_UPDATEINIFILE = 0x01; // guarda en HKCU\Control Panel\Mouse
    internal const uint SPIF_SENDCHANGE = 0x02;    // avisa a las apps abiertas

    /// <summary>
    /// Para SPI_GETMOUSE / SPI_SETMOUSE, pvParam es un arreglo de 3 enteros:
    /// [0] umbral 1, [1] umbral 2, [2] aceleración (0 = "Mejorar precisión del puntero" apagado).
    /// </summary>
    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool SystemParametersInfo(uint uiAction, uint uiParam, [In, Out] int[] pvParam, uint fWinIni);
}
