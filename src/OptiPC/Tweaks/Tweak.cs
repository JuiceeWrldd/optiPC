using OptiPC.Core;

namespace OptiPC.Tweaks;

public enum Risk { Seguro, Precaucion, Riesgoso }

/// <summary>Un ajuste: qué hace, su contra honesta, y cómo aplicarlo y deshacerlo.</summary>
public abstract class Tweak
{
    public required string Id { get; init; }
    public required string Title { get; init; }
    public required string Category { get; init; }
    public required Risk Risk { get; init; }
    /// <summary>Qué hace y qué efecto real tiene.</summary>
    public required string Description { get; init; }
    /// <summary>La contra, dicha con honestidad.</summary>
    public required string Downside { get; init; }

    /// <summary>Si es false, el ajuste se oculta (p. ej. ajustes NVIDIA en un equipo AMD).</summary>
    public Func<HardwareInfo, bool> AppliesTo { get; init; } = _ => true;

    public abstract bool IsApplied();

    /// <summary>Guarda el valor original (si no estaba guardado) y aplica el cambio.</summary>
    public abstract void Apply();

    /// <summary>Restaura el valor original guardado y borra el respaldo.</summary>
    public abstract void Undo();

    public bool HasBackup => BackupStore.Has(Id);
}
