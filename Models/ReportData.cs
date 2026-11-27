using System.Windows.Media;
using ReportBuilder.Helpers;

namespace ReportBuilder.Models;

public sealed record AccentOption(string Name, string Hex)
{
    public Brush Brush { get; } = BrushUtil.Frozen(Hex);
}

public static class AccentPalette
{
    public static IReadOnlyList<AccentOption> All { get; } =
    [
        new("Neon Cyan", "#00E5FF"),
        new("Neon Türkis", "#00D2C6"),
        new("Neon Grün", "#22FF88"),
        new("Neon Blau", "#58A6FF"),
        new("Amber", "#FFB020"),
    ];
}

public sealed record KpiData(string Value, double Delta);
public sealed record SeriesPoint(string Label, double Value);
public sealed record ProgressData(string Label, double Percent);

public sealed record TableRowData(string Name, string Value, double Change, string Status)
{
    private static readonly Brush Ok = BrushUtil.Frozen("#22FF88");
    private static readonly Brush Warn = BrushUtil.Frozen("#FFB020");
    private static readonly Brush Crit = BrushUtil.Frozen("#FF5A6A");

    public string ChangeText => $"{(Change >= 0 ? "+" : "")}{Change:0.0} %";
    public Brush StatusBrush => Status switch { "OK" => Ok, "Achtung" => Warn, _ => Crit };
}

public sealed record BarItem(string Label, double Value)
{
    /// <summary>Balkenhöhe in Pixeln (Wert 0–100 → max. 150 px).</summary>
    public double BarHeight => Math.Max(6, Value * 1.5);
    public string ValueText => $"{Value:0}";
}

public sealed record LibraryItem(string Name, string Description, string Glyph, BlockKind Kind);