#pragma warning disable MVVMTK0034
using System.Collections.ObjectModel;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using ReportBuilder.Services;

namespace ReportBuilder.Models;

public enum BlockKind { Kpi, Bar, Donut, Progress, Table, Note }

public abstract partial class ReportBlock : ObservableObject
{
    protected IReportDataService Data { get; }

    protected ReportBlock(IReportDataService data, BlockKind kind, string title, bool fullWidth, AccentOption accent)
    {
        Data = data;
        Kind = kind;
        _title = title;
        _isFullWidth = fullWidth;
        _accent = accent;
        _dataSource = data.DataSources[0];
        _period = data.Periods[0];
    }

    public BlockKind Kind { get; }

    [ObservableProperty] private string _title;
    [ObservableProperty] private string _dataSource;
    [ObservableProperty] private string _period;
    [ObservableProperty] private bool _isFullWidth;
    [ObservableProperty] private bool _showTitle = true;
    [ObservableProperty] private string _body = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(AccentBrush))] private AccentOption _accent;

    public Brush AccentBrush => Accent.Brush;
    public virtual bool UsesData => true;
    public virtual bool IsNote => false;

    public string KindName => Kind switch
    {
        BlockKind.Kpi => "KPI-Karte",
        BlockKind.Bar => "Balkendiagramm",
        BlockKind.Donut => "Kreisdiagramm",
        BlockKind.Progress => "Fortschrittsanzeige",
        BlockKind.Table => "Tabelle",
        _ => "Textblock",
    };

    partial void OnDataSourceChanged(string value) => Refresh();
    partial void OnPeriodChanged(string value) => Refresh();

    public abstract void Refresh();
}

public sealed partial class KpiBlock : ReportBlock
{
    [ObservableProperty] private string _value = "–";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(DeltaText)), NotifyPropertyChangedFor(nameof(IsPositive))]
    private double _delta;

    public string DeltaText => $"{(Delta >= 0 ? "▲ +" : "▼ ")}{Delta:0.0} %";
    public bool IsPositive => Delta >= 0;

    public KpiBlock(IReportDataService data, AccentOption accent)
        : base(data, BlockKind.Kpi, "Kennzahl", false, accent) => Refresh();

    public override void Refresh()
    {
        var k = Data.GetKpi(DataSource, Period);
        Value = k.Value;
        Delta = k.Delta;
    }
}

public sealed partial class BarChartBlock : ReportBlock
{
    public ObservableCollection<BarItem> Bars { get; } = new();

    public BarChartBlock(IReportDataService data, AccentOption accent)
        : base(data, BlockKind.Bar, "Verlauf", false, accent) => Refresh();

    public override void Refresh()
    {
        Bars.Clear();
        foreach (var p in Data.GetSeries(DataSource, Period))
            Bars.Add(new BarItem(p.Label, p.Value));
    }
}

public sealed partial class DonutBlock : ReportBlock
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(Remaining))] private double _percent;
    public double Remaining => 100 - Percent;

    public DonutBlock(IReportDataService data, AccentOption accent)
        : base(data, BlockKind.Donut, "Zielerreichung", false, accent) => Refresh();

    public override void Refresh() => Percent = Data.GetPercent(DataSource, Period);
}

public sealed partial class ProgressBlock : ReportBlock
{
    public ObservableCollection<ProgressData> Items { get; } = new();

    public ProgressBlock(IReportDataService data, AccentOption accent)
        : base(data, BlockKind.Progress, "Fortschritt", false, accent) => Refresh();

    public override void Refresh()
    {
        Items.Clear();
        foreach (var p in Data.GetProgress(DataSource, Period)) Items.Add(p);
    }
}

public sealed partial class TableBlock : ReportBlock
{
    public ObservableCollection<TableRowData> Rows { get; } = new();

    public TableBlock(IReportDataService data, AccentOption accent)
        : base(data, BlockKind.Table, "Detailauswertung", true, accent) => Refresh();

    public override void Refresh()
    {
        Rows.Clear();
        foreach (var r in Data.GetTable(DataSource, Period)) Rows.Add(r);
    }
}

public sealed partial class NoteBlock : ReportBlock
{
    public override bool UsesData => false;
    public override bool IsNote => true;

    public NoteBlock(IReportDataService data, AccentOption accent)
        : base(data, BlockKind.Note, "Anmerkung", true, accent)
        => Body = "Hier steht Ihr Kommentar zum Bericht. Der Text lässt sich rechts im Eigenschaften-Panel bearbeiten.";

    public override void Refresh() { }
}

public sealed class ReportBlockFactory
{
    private readonly IReportDataService _data;
    private int _counter;

    public ReportBlockFactory(IReportDataService data) => _data = data;

    public ReportBlock Create(BlockKind kind)
    {
        var accent = AccentPalette.All[_counter++ % AccentPalette.All.Count];
        return kind switch
        {
            BlockKind.Kpi => new KpiBlock(_data, accent),
            BlockKind.Bar => new BarChartBlock(_data, accent),
            BlockKind.Donut => new DonutBlock(_data, accent),
            BlockKind.Progress => new ProgressBlock(_data, accent),
            BlockKind.Table => new TableBlock(_data, accent),
            _ => new NoteBlock(_data, accent),
        };
    }
}