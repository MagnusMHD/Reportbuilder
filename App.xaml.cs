using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using Microsoft.Extensions.DependencyInjection;
using ReportBuilder.Services;
using ReportBuilder.ViewModels;

namespace ReportBuilder;

public partial class App : Application
{
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Zahlen/Datum in WPF-Bindings im System-Format (statt en-US)
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag)));

        var sc = new ServiceCollection();
        sc.AddSingleton<IReportDataService, ReportDataService>();
        sc.AddSingleton<IExportService, ExportService>();
        sc.AddSingleton<IWindowService, WindowService>();
        sc.AddSingleton<Models.ReportBlockFactory>();
        sc.AddSingleton<DashboardViewModel>();
        sc.AddSingleton<ReportBuilderViewModel>();
        sc.AddSingleton<MainViewModel>();
        sc.AddSingleton<MainWindow>();
        _services = sc.BuildServiceProvider();

        var window = _services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _services?.Dispose();
        base.OnExit(e);
    }
}