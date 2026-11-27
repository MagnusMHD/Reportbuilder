using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace ReportBuilder.Converters;

public sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value is bool b && !b;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => value is bool b && !b;
}

public sealed class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>true, wenn value.ToString() == parameter (für aktive Navigation).</summary>
public sealed class EqualsConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        string.Equals(value?.ToString(), p?.ToString(), StringComparison.Ordinal);
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>Prozent (0-100) → StrokeDashArray für den Donut-Ring (Ø140, Strichstärke 14).</summary>
public sealed class PercentToDashConverter : IValueConverter
{
    private const double Circumference = Math.PI * (140 - 14) / 14.0; // in Einheiten der Strichstärke
    public object Convert(object value, Type t, object p, CultureInfo c)
    {
        double pct = Math.Clamp(System.Convert.ToDouble(value ?? 0, CultureInfo.InvariantCulture), 0, 100);
        double len = Math.Max(0.01, pct / 100.0 * Circumference - 1);
        return new DoubleCollection { len, 1000 };
    }
    public object ConvertBack(object value, Type t, object p, CultureInfo c) => throw new NotSupportedException();
}

/// <summary>Breite eines Bausteins: halbe oder volle Breite, abhängig von der Canvas-Breite.</summary>
public sealed class BlockWidthConverter : IMultiValueConverter
{
    public object Convert(object[] v, Type t, object p, CultureInfo c)
    {
        double w = v.Length > 0 && v[0] is double d ? d : 0;
        bool full = v.Length > 1 && v[1] is bool b && b;
        if (w <= 0 || double.IsNaN(w)) return 320d;

        double avail = Math.Max(300, w - 16);
        double half = Math.Floor(avail / 2) - 21;
        return full || half < 330 ? avail - 21 : half;
    }
    public object[] ConvertBack(object value, Type[] t, object p, CultureInfo c) => throw new NotSupportedException();
}