using System.Windows;
using ReportBuilder.ViewModels;

namespace ReportBuilder;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}