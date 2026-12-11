using System.Text;
using System.Windows;
using OptiPC.Core;
using OptiPC.Tweaks;

namespace OptiPC;

public partial class MainWindow : Window
{
    private readonly HardwareInfo _hw;

    public MainWindow()
    {
        InitializeComponent();

        _hw = HardwareInfo.Detect();
        HwText.Text = DescribeHardware(_hw);
        TweakList.ItemsSource = TweakCatalog.For(_hw).Select(t => new TweakItem(t)).ToList();
        PathsText.Text = $"{Log.FilePath}   ·   {BackupStore.FilePath}";
    }

    private static string DescribeHardware(HardwareInfo hw)
    {
        var sb = new StringBuilder();
        if (hw.Manufacturer.Length + hw.Model.Length > 0)
            sb.AppendLine($"Equipo: {hw.Manufacturer} {hw.Model}".Trim());
        sb.AppendLine($"Procesador: {hw.Cpu}");
        sb.AppendLine($"Memoria RAM: {hw.RamGb:0.#} GB");

        if (hw.Gpus.Count == 0)
            sb.AppendLine("Gráfica: no detectada");
        else
            foreach (var g in hw.Gpus)
                sb.AppendLine($"Gráfica: {g.Name}");

        sb.AppendLine($"Sistema: {hw.WindowsName}");
        sb.Append($"Disco {hw.SystemDrive.TrimEnd('\\')}: {hw.DiskFreeGb:0} GB libres de {hw.DiskTotalGb:0} GB");
        if (hw.DiskTotalGb > 0 && hw.DiskFreeGb / hw.DiskTotalGb < 0.15)
            sb.Append("  ⚠ poco espacio libre");
        return sb.ToString();
    }

    private void Apply_Click(object sender, RoutedEventArgs e) => Run(sender, t => t.Apply(), "aplicar");

    private void Undo_Click(object sender, RoutedEventArgs e) => Run(sender, t => t.Undo(), "deshacer");

    private static void Run(object sender, Action<Tweak> action, string verb)
    {
        if ((sender as FrameworkElement)?.DataContext is not TweakItem item) return;
        try
        {
            action(item.Tweak);
        }
        catch (Exception ex)
        {
            Log.Write($"[{item.Tweak.Id}] Error al {verb}: {ex}");
            MessageBox.Show($"No se pudo {verb} \"{item.Title}\":\n{ex.Message}", "OptiPC",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        item.Refresh();
    }
}
