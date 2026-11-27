# Report Studio – WPF (.NET 8) · Dark Neumorphism

Start (Windows, .NET 8 SDK):

    dotnet run

Struktur
- Themes/Colors.xaml        Farbpalette, Gradienten (konvex/konkav)
- Themes/Styles.xaml        Fenster, Card, Buttons, TextBox, ComboBox, Switch, ProgressBar, ScrollBar, DataGrid
- Themes/BlockTemplates.xaml  DataTemplates der Report-Bausteine (KPI, Balken, Donut, Fortschritt, Tabelle, Text)
- Models/                   ReportBlock-Typen + Factory
- Services/                 Demo-Daten (IReportDataService), HTML-Export, WindowService
- ViewModels/               MVVM (CommunityToolkit.Mvvm)
- Views/                    DashboardView, ReportBuilderView

Hinweise
- Icons: Segoe Fluent Icons (Win 11) bzw. Segoe MDL2 Assets (Win 10). Glyph-Codes ggf. in der Zeichentabelle prüfen.
- Echte Daten: IReportDataService durch eigene Implementierung ersetzen (App.xaml.cs).
- Export: HTML; im Browser "Drucken → Als PDF speichern".