using Microsoft.Win32;
using OptiPC.Core;

namespace OptiPC.Tweaks;

/// <summary>Lista de ajustes. Etapa 1: solo ajustes Seguros en HKCU (no requieren administrador).</summary>
public static class TweakCatalog
{
    public static IReadOnlyList<Tweak> All { get; } = new Tweak[]
    {
        new RegistryTweak
        {
            Id = "gamedvr-off",
            Title = "Apagar Game DVR (grabación de la Xbox Game Bar)",
            Category = "Juegos",
            Risk = Risk.Seguro,
            Description = "Desactiva la captura de juegos de Windows. Si tenías activada la grabación " +
                          "en segundo plano, deja de gastar GPU y disco mientras juegas. Si nunca la " +
                          "activaste, la mejora será pequeña.",
            Downside = "Dejan de funcionar las capturas y grabaciones de la Game Bar (Win+Alt+R, Win+Alt+G). " +
                       "No afecta a la grabación de NVIDIA App ni de AMD Adrenalin.",
            Changes = new[]
            {
                new RegistryChange(RegistryHive.CurrentUser, @"System\GameConfigStore",
                    "GameDVR_Enabled", RegistryValueKind.DWord, 0),
                new RegistryChange(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\GameDVR",
                    "AppCaptureEnabled", RegistryValueKind.DWord, 0),
            },
        },

        new MouseAccelerationTweak
        {
            Id = "mouse-accel-off",
            Title = "Quitar la aceleración del mouse",
            Category = "Juegos",
            Risk = Risk.Seguro,
            Description = "Apaga \"Mejorar precisión del puntero\". El cursor se mueve siempre la misma " +
                          "distancia por el mismo movimiento físico, lo que hace la puntería más constante. " +
                          "Se aplica al instante.",
            Downside = "Al principio el puntero puede sentirse más lento; quizás tengas que subir la " +
                       "sensibilidad o los DPI. También afecta a touchpads que no son de precisión.",
        },

        new RegistryTweak
        {
            Id = "advertising-id-off",
            Title = "Desactivar el ID de publicidad",
            Category = "Privacidad",
            Risk = Risk.Seguro,
            Description = "Impide que las apps usen tu identificador de publicidad para mostrarte " +
                          "anuncios personalizados. Es un ajuste de privacidad, no de rendimiento.",
            Downside = "Ninguna práctica: los anuncios que veas en apps serán menos personalizados.",
            Changes = new[]
            {
                new RegistryChange(RegistryHive.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo",
                    "Enabled", RegistryValueKind.DWord, 0),
            },
        },
    };

    public static IEnumerable<Tweak> For(HardwareInfo hw) => All.Where(t => t.AppliesTo(hw));
}
