using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ReportBuilder.Models;
using ReportBuilder.Services;

namespace ReportBuilder.ViewModels;

// ───────────────────────── Shell ─────────────────────────
public partial class MainViewModel : ObservableObject
{
    private readonly DashboardViewModel _dashboard;
    private readonly ReportBuilderViewModel _builder;
    private readonly IWindowService _window;

    public MainViewModel(DashboardViewModel dashboard, ReportBuilderViewModel builder, IWindowService window)
    {
        _dashboard = dashboard;
        _builder = builder;
        _window = window;
        _currentPage = builder;
        Navigate("Builder");
    }

    [ObservableProperty] private ObservableObject _currentPage;
    [ObservableProperty] private string _activeKey = "Builder";
    [ObservableProperty] private string _pageTitle = "";
    [ObservableProperty] private string _pageSubtitle = "";
    [ObservableProperty] private bool _isSidebarExpanded = true;

    [RelayCommand]
    private void Navigate(string key)
    {
        ActiveKey = key;
        if (key == "Dashboard")
        {
            CurrentPage = _dashboard;
            PageTitle = "Dashboard";
            PageSubtitle = "Live-Kennzahlen auf einen Blick";
        }
        else
        {
            CurrentPage = _builder;
            PageTitle = "Report Builder";
            PageSubtitle = "Berichte aus Bausteinen zusammenstellen";
        }
    }

    [RelayCommand] private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;
    [RelayCommand] private void Minimize() => _window.Minimize();
    [RelayCommand] private void ToggleMaximize() => _window.ToggleMaximize();
    [RelayCommand] private void CloseWindow() => _window.Close();
}

// ───────────────────────── Dashboard ─────────────────────────
public partial class DashboardViewModel : ObservableObject
{
    private readonly Random _rng = new();
    private double _live = 1280;

    public DashboardViewModel(ReportBlockFactory factory)
    {
        Revenue = (KpiBlock)factory.Create(BlockKind.Kpi);
        Revenue.Title = "Umsatz";
        Revenue.DataSource = "Umsatz";

        LiveUsers = (KpiBlock)factory.Create(BlockKind.Kpi);
        LiveUsers.Title = "Live-Nutzer ●";
        LiveUsers.DataSource = "Nutzeraktivität";
        LiveUsers.Value = _live.ToString("N0");

        Tickets = (KpiBlock)factory.Create(BlockKind.Kpi);
        Tickets.Title = "Offene Tickets";
        Tickets.DataSource = "Support-Tickets";

        Kpis = [Revenue, LiveUsers, Tickets];

        Activity = (BarChartBlock)factory.Create(BlockKind.Bar);
        Activity.Title = "Aktivitätsübersicht";
        Activity.DataSource = "Nutzeraktivität";

        Goal = (DonutBlock)factory.Create(BlockKind.Donut);
        Goal.Title = "Quartalsziel";

        Targets = (ProgressBlock)factory.Create(BlockKind.Progress);
        Targets.Title = "Teamziele";

        Regions = (TableBlock)factory.Create(BlockKind.Table);
        Regions.Title = "Top-Regionen";
        Regions.IsFullWidth = false;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) =>
        {
            _live = Math.Max(900, _live + _rng.Next(-40, 46));
            LiveUsers.Value = _live.ToString("N0");
            LiveUsers.Delta = Math.Round(_rng.NextDouble() * 8 - 1, 1);
        };
        timer.Start();
    }

    public string Today => DateTime.Now.ToString("dddd, d. MMMM yyyy");
    public KpiBlock Revenue { get; }
    public KpiBlock LiveUsers { get; }
    public KpiBlock Tickets { get; }
    public ObservableCollection<ReportBlock> Kpis { get; }
    public BarChartBlock Activity { get; }
    public DonutBlock Goal { get; }
    public ProgressBlock Targets { get; }
    public TableBlock Regions { get; }
}

// ───────────────────────── Report Builder ─────────────────────────
public partial class ReportBuilderViewModel : ObservableObject
{
    private readonly ReportBlockFactory _factory;
    private readonly IExportService _export;

    public ReportBuilderViewModel(IReportDataService data, ReportBlockFactory factory, IExportService export)
    {
        _factory = factory;
        _export = export;
        DataSources = data.DataSources;
        Periods = data.Periods;

        Library =
        [
            new("KPI-Karte", "Kennzahl mit Trend", "\uE945", BlockKind.Kpi),
            new("Balkendiagramm", "Verlauf über die Zeit", "\uE9D9", BlockKind.Bar),
            new("Kreisdiagramm", "Zielerreichung in Prozent", "\uEB05", BlockKind.Donut),
            new("Fortschritt", "Mehrere Fortschrittsbalken", "\uE9D2", BlockKind.Progress),
            new("Tabelle", "Detailwerte mit Status", "\uE80A", BlockKind.Table),
            new("Textblock", "Kommentar oder Fazit", "\uE70F", BlockKind.Note),
        ];

        Blocks.CollectionChanged += (_, _) =>
        {
            OnPropertyChanged(nameof(IsEmpty));
            OnPropertyChanged(nameof(BlockCount));
        };

        Seed();
    }

    public ObservableCollection<ReportBlock> Blocks { get; } = new();
    public IReadOnlyList<LibraryItem> Library { get; }
    public IReadOnlyList<string> DataSources { get; }
    public IReadOnlyList<string> Periods { get; }
    public IReadOnlyList<AccentOption> Accents => AccentPalette.All;

    [ObservableProperty] private string _reportName = "Quartalsbericht Q4";
    [ObservableProperty] private bool _isPreview;
    [ObservableProperty] private string _statusMessage = "Bereit";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSelection))]
    [NotifyCanExecuteChangedFor(nameof(RemoveSelectedCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    private ReportBlock? _selectedBlock;

    public bool HasSelection => SelectedBlock is not null;
    public bool IsEmpty => Blocks.Count == 0;
    public int BlockCount => Blocks.Count;

    private void Seed()
    {
        var k1 = _factory.Create(BlockKind.Kpi); k1.Title = "Umsatz"; k1.DataSource = "Umsatz";
        var k2 = _factory.Create(BlockKind.Kpi); k2.Title = "Aktive Nutzer"; k2.DataSource = "Nutzeraktivität";
        var bar = _factory.Create(BlockKind.Bar); bar.Title = "Umsatzverlauf"; bar.DataSource = "Umsatz";
        var donut = _factory.Create(BlockKind.Donut);
        var table = _factory.Create(BlockKind.Table); table.Title = "Regionen im Vergleich"; table.DataSource = "Umsatz";
        foreach (var b in new[] { k1, k2, bar, donut, table }) Blocks.Add(b);
    }

    [RelayCommand]
    private void AddBlock(LibraryItem? item)
    {
        if (item is null) return;
        var block = _factory.Create(item.Kind);
        Blocks.Add(block);
        SelectedBlock = block;
        IsPreview = false;
        StatusMessage = $"„{item.Name}“ hinzugefügt";
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void RemoveSelected()
    {
        if (SelectedBlock is null) return;
        int i = Blocks.IndexOf(SelectedBlock);
        Blocks.Remove(SelectedBlock);
        SelectedBlock = Blocks.Count == 0 ? null : Blocks[Math.Min(i, Blocks.Count - 1)];
        StatusMessage = "Baustein entfernt";
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void MoveUp()
    {
        var sel = SelectedBlock;
        if (sel is null) return;
        int i = Blocks.IndexOf(sel);
        if (i <= 0) return;
        Blocks.Move(i, i - 1);
        SelectedBlock = sel;
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void MoveDown()
    {
        var sel = SelectedBlock;
        if (sel is null) return;
        int i = Blocks.IndexOf(sel);
        if (i < 0 || i >= Blocks.Count - 1) return;
        Blocks.Move(i, i + 1);
        SelectedBlock = sel;
    }

    [RelayCommand]
    private void Clear()
    {
        Blocks.Clear();
        SelectedBlock = null;
        StatusMessage = "Bericht geleert";
    }

    [RelayCommand]
    private void TogglePreview()
    {
        IsPreview = !IsPreview;
        if (IsPreview) SelectedBlock = null;
    }

    [RelayCommand]
    private void Export()
    {
        var path = _export.ExportHtml(ReportName, Blocks);
        StatusMessage = path is null ? "Export abgebrochen" : $"Exportiert: {path}";
    }
}