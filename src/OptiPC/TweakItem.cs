using System.ComponentModel;
using System.Windows.Media;
using OptiPC.Core;
using OptiPC.Tweaks;

namespace OptiPC;

/// <summary>Lo que muestra la tarjeta de un ajuste en la ventana.</summary>
public sealed class TweakItem : INotifyPropertyChanged
{
    public Tweak Tweak { get; }

    public TweakItem(Tweak tweak)
    {
        Tweak = tweak;
        Refresh();
    }

    public string Title => Tweak.Title;
    public string Category => Tweak.Category;
    public string Description => Tweak.Description;
    public string Downside => "Contra: " + Tweak.Downside;

    public string RiskText => Tweak.Risk switch
    {
        Risk.Seguro => "Seguro",
        Risk.Precaucion => "Precaución",
        _ => "Riesgoso",
    };

    public Brush RiskBrush => Tweak.Risk switch
    {
        Risk.Seguro => new SolidColorBrush(Color.FromRgb(0x23, 0xA5, 0x59)),
        Risk.Precaucion => new SolidColorBrush(Color.FromRgb(0xE0, 0x9B, 0x16)),
        _ => new SolidColorBrush(Color.FromRgb(0xDA, 0x37, 0x3C)),
    };

    public string StatusText { get; private set; } = "";
    public bool CanApply { get; private set; }
    public bool CanUndo { get; private set; }

    public void Refresh()
    {
        bool applied;
        try { applied = Tweak.IsApplied(); }
        catch (Exception ex)
        {
            Log.Write($"[{Tweak.Id}] No se pudo leer el estado: {ex.Message}");
            applied = false;
        }

        bool hasBackup = Tweak.HasBackup;
        StatusText = applied
            ? (hasBackup ? "Aplicado por OptiPC" : "Ya estaba así en tu equipo")
            : "No aplicado";
        CanApply = !applied;
        CanUndo = hasBackup;

        OnChanged(nameof(StatusText));
        OnChanged(nameof(CanApply));
        OnChanged(nameof(CanUndo));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
