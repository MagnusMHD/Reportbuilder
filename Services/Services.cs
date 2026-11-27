using System.Globalization;
using System.Net;
using System.Text;
using System.Windows;
using Microsoft.Win32;
using ReportBuilder.Models;

namespace ReportBuilder.Services;

// ───────────────────────── Daten ─────────────────────────
public interface IReportDataService
{
    IReadOnlyList<string> DataSources { get; }
    IReadOnlyList<string> Periods { get; }
    KpiData GetKpi(string source, string period);
    IReadOnlyList<SeriesPoint> GetSeries(string source, string period);
    double GetPercent(string source, string period);
    IReadOnlyList<ProgressData> GetProgress(string source, string period);
    IReadOnlyList<TableRowData> GetTable(string source, string period);
}

/// <summary>Deterministische Demo-Daten. Hier später echte Datenbank/API anbinden.</summary>
public sealed class ReportDataService : IReportDataService
{
    private static readonly string[] Days = ["Mo", "Di", "Mi", "Do", "Fr", "Sa", "So"];
    private static readonly string[] Weeks = ["KW 1", "KW 2", "KW 3", "KW 4"];
    private static readonly string[] Months = ["Jan", "Feb", "Mär", "Apr", "Mai", "Jun", "Jul", "Aug", "Sep", "Okt", "Nov", "Dez"];

    public IReadOnlyList<string> DataSources { get; } = ["Umsatz", "Nutzeraktivität", "Lagerbestand", "Support-Tickets"];
    public IReadOnlyList<string> Periods { get; } = ["Letzte 7 Tage", "Letzte 30 Tage", "Dieses Jahr"];

    private static Random Rng(string a, string b, int salt)
    {
        int h = salt;
        foreach (var c in a + "|" + b) h = unchecked(h * 31 + c);
        return new Random(h);
    }

    private static double BaseValue(string source) => source switch
    {
        "Umsatz" => 120_000,
        "Nutzeraktivität" => 8_400,
        "Lagerbestand" => 2_300,
        _ => 340,
    };

    private double PeriodFactor(string period) => period == Periods[0] ? 1 : period == Periods[1] ? 4 : 48;

    private static string Format(string source, double v) =>
        source == "Umsatz" ? $"{v:N0} €" : $"{v:N0}";

    public KpiData GetKpi(string source, string period)
    {
        var r = Rng(source, period, 1);
        double v = BaseValue(source) * PeriodFactor(period) * (0.85 + r.NextDouble() * 0.4);
        double delta = Math.Round(r.NextDouble() * 22 - 6, 1);
        return new KpiData(Format(source, v), delta);
    }

    public IReadOnlyList<SeriesPoint> GetSeries(string source, string period)
    {
        var r = Rng(source, period, 2);
        var labels = period == Periods[0] ? Days : period == Periods[1] ? Weeks : Months;
        return labels.Select(l => new SeriesPoint(l, Math.Round(22 + r.NextDouble() * 78))).ToList();
    }

    public double GetPercent(string source, string period) =>
        Math.Round(55 + Rng(source, period, 3).NextDouble() * 42);

    public IReadOnlyList<ProgressData> GetProgress(string source, string period)
    {
        var r = Rng(source, period, 4);
        string[] labels = ["Zielerreichung", "Auslastung", "Qualität", "Termintreue"];
        return labels.Select(l => new ProgressData(l, Math.Round(35 + r.NextDouble() * 63))).ToList();
    }

    public IReadOnlyList<TableRowData> GetTable(string source, string period)
    {
        var r = Rng(source, period, 5);
        string[] names = source switch
        {
            "Umsatz" => ["Region Nord", "Region Süd", "Region Ost", "Region West", "Online-Shop"],
            "Nutzeraktivität" => ["Web-App", "iOS", "Android", "API", "Desktop"],
            "Lagerbestand" => ["Artikel A-100", "Artikel B-220", "Artikel C-310", "Artikel D-045", "Artikel E-870"],
            _ => ["Zahlung", "Login", "Export", "Fehlerbericht", "Feature-Wunsch"],
        };
        double unit = BaseValue(source) * PeriodFactor(period) / 4;
        return names.Select(n =>
        {
            double change = Math.Round(r.NextDouble() * 23 - 9, 1);
            string status = change >= 2 ? "OK" : change >= -2 ? "Achtung" : "Kritisch";
            return new TableRowData(n, Format(source, unit * (0.5 + r.NextDouble())), change, status);
        }).ToList();
    }
}

// ───────────────────────── Fenster ─────────────────────────
public interface IWindowService
{
    void Minimize();
    void ToggleMaximize();
    void Close();
}

public sealed class WindowService : IWindowService
{
    private static Window? W => Application.Current?.MainWindow;
    public void Minimize() { if (W != null) W.WindowState = WindowState.Minimized; }
    public void ToggleMaximize()
    {
        if (W != null) W.WindowState = W.WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }
    public void Close() => W?.Close();
}

// ───────────────────────── Export ─────────────────────────
public interface IExportService
{
    /// <summary>Exportiert den Bericht als HTML (im Browser → "Drucken → Als PDF speichern"). Gibt den Pfad zurück oder null bei Abbruch.</summary>
    string? ExportHtml(string reportName, IEnumerable<ReportBlock> blocks);
}

public sealed class ExportService : IExportService
{
    public string? ExportHtml(string reportName, IEnumerable<ReportBlock> blocks)
    {
        var safe = string.Concat(reportName.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));
        var dlg = new SaveFileDialog
        {
            Filter = "HTML-Bericht (*.html)|*.html",
            FileName = string.IsNullOrWhiteSpace(safe) ? "Bericht" : safe,
            DefaultExt = ".html",
        };
        if (dlg.ShowDialog() != true) return null;
        File.WriteAllText(dlg.FileName, Build(reportName, blocks), Encoding.UTF8);
        return dlg.FileName;
    }

    private static string E(string? s) => WebUtility.HtmlEncode(s ?? "");
    private static string N(double d) => d.ToString("0.##", CultureInfo.InvariantCulture);

    private static string Build(string name, IEnumerable<ReportBlock> blocks)
    {
        var sb = new StringBuilder();
        sb.Append("""
<!DOCTYPE html><html lang="de"><head><meta charset="utf-8"><title>
""").Append(E(name)).Append("""
</title><style>
body{margin:0;padding:48px;background:#15181F;color:#fff;font-family:'Segoe UI Variable Display','Segoe UI',sans-serif}
h1{font-size:40px;font-weight:600;margin:0 0 8px}.sub{color:#B7BDCA;margin-bottom:32px}
.grid{display:flex;flex-wrap:wrap;gap:24px}
.card{background:linear-gradient(135deg,#283040,#1E2430);border-radius:24px;padding:28px;box-shadow:14px 14px 40px rgba(14,16,21,.55),-8px -8px 24px rgba(48,56,69,.3);box-sizing:border-box;break-inside:avoid}
.half{width:calc(50% - 12px)}.full{width:100%}
h2{margin:0 0 4px;font-size:18px}.meta{color:#B7BDCA;font-size:12px;margin-bottom:18px}
.kpi{font-size:40px;font-weight:600}.bars{display:flex;align-items:flex-end;gap:8px;height:180px}
.bar{flex:1;border-radius:10px 10px 4px 4px;position:relative;min-height:6px}
.bar span{position:absolute;top:100%;left:0;right:0;text-align:center;font-size:12px;color:#B7BDCA;margin-top:6px}
.track{height:10px;background:#13161C;border-radius:5px;margin:6px 0 14px}.fill{height:10px;border-radius:5px}
table{width:100%;border-collapse:collapse}th{color:#B7BDCA;font-size:12px;text-align:left;padding:8px 12px}
td{padding:10px 12px}tr:nth-child(even) td{background:rgba(255,255,255,.05)}
@media print{body{background:#15181F;-webkit-print-color-adjust:exact;print-color-adjust:exact}}
</style></head><body>
""");
        sb.Append($"<h1>{E(name)}</h1><div class=\"sub\">Erstellt am {DateTime.Now:dd.MM.yyyy HH:mm}</div><div class=\"grid\">");

        foreach (var b in blocks)
        {
            string hex = b.Accent.Hex;
            sb.Append($"<section class=\"card {(b.IsFullWidth ? "full" : "half")}\">");
            if (b.ShowTitle)
            {
                sb.Append($"<h2>{E(b.Title)}</h2>");
                if (b.UsesData) sb.Append($"<div class=\"meta\">{E(b.DataSource)} · {E(b.Period)}</div>");
            }
            switch (b)
            {
                case KpiBlock k:
                    sb.Append($"<div class=\"kpi\">{E(k.Value)}</div><div style=\"color:{(k.IsPositive ? "#22FF88" : "#FF5A6A")};margin-top:8px\">{E(k.DeltaText)}</div>");
                    break;
                case BarChartBlock bc:
                    sb.Append("<div class=\"bars\" style=\"margin-bottom:28px\">");
                    foreach (var bar in bc.Bars)
                        sb.Append($"<div class=\"bar\" style=\"height:{N(bar.BarHeight)}px;background:{hex}\"><span>{E(bar.Label)}</span></div>");
                    sb.Append("</div>");
                    break;
                case DonutBlock d:
                    sb.Append($"<div class=\"kpi\" style=\"color:{hex}\">{N(d.Percent)} %</div><div class=\"track\"><div class=\"fill\" style=\"width:{N(d.Percent)}%;background:{hex}\"></div></div><div class=\"meta\">Verbleibend: {N(d.Remaining)} %</div>");
                    break;
                case ProgressBlock p:
                    foreach (var it in p.Items)
                        sb.Append($"<div>{E(it.Label)} – {N(it.Percent)} %</div><div class=\"track\"><div class=\"fill\" style=\"width:{N(it.Percent)}%;background:{hex}\"></div></div>");
                    break;
                case TableBlock t:
                    sb.Append("<table><tr><th>Name</th><th>Wert</th><th>Veränderung</th><th>Status</th></tr>");
                    foreach (var r in t.Rows)
                        sb.Append($"<tr><td>{E(r.Name)}</td><td>{E(r.Value)}</td><td>{E(r.ChangeText)}</td><td>{E(r.Status)}</td></tr>");
                    sb.Append("</table>");
                    break;
                case NoteBlock n:
                    sb.Append($"<p style=\"line-height:1.6;color:#B7BDCA;white-space:pre-wrap\">{E(n.Body)}</p>");
                    break;
            }
            sb.Append("</section>");
        }
        sb.Append("</div></body></html>");
        return sb.ToString();
    }
}