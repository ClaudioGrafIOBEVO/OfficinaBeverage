using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using OfficinaBeverage.Domain.Enums;

namespace Officina.WPF.Converters;

/// <summary>True → Visible, False → Collapsed</summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        value is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type t, object p, CultureInfo c) =>
        value is Visibility.Visible;
}

/// <summary>Converte StatoOrdine in colore brush per badge</summary>
public class StatoOrdineToBrushConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        StatoOrdine.Aperto          => new SolidColorBrush(Color.FromRgb(59, 139, 212)),
        StatoOrdine.InCorso         => new SolidColorBrush(Color.FromRgb(29, 158, 117)),
        StatoOrdine.InAttesaRicambi => new SolidColorBrush(Color.FromRgb(239, 159, 39)),
        StatoOrdine.InCollaudo      => new SolidColorBrush(Color.FromRgb(83, 74, 183)),
        StatoOrdine.Completato      => new SolidColorBrush(Color.FromRgb(99, 153, 34)),
        StatoOrdine.Annullato       => new SolidColorBrush(Color.FromRgb(226, 75, 74)),
        _                           => new SolidColorBrush(Colors.Gray)
    };

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}

/// <summary>Converte StatoImpianto in colore</summary>
public class StatoImpiantoToBrushConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        StatoImpianto.InAttesa      => new SolidColorBrush(Color.FromRgb(136, 135, 128)),
        StatoImpianto.InLavorazione => new SolidColorBrush(Color.FromRgb(29, 158, 117)),
        StatoImpianto.InCollaudo    => new SolidColorBrush(Color.FromRgb(83, 74, 183)),
        StatoImpianto.Completato    => new SolidColorBrush(Color.FromRgb(99, 153, 34)),
        StatoImpianto.Consegnato    => new SolidColorBrush(Color.FromRgb(99, 153, 34)),
        StatoImpianto.Sospeso       => new SolidColorBrush(Color.FromRgb(239, 159, 39)),
        _                           => new SolidColorBrush(Colors.Gray)
    };

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}

/// <summary>Priorità numerica → testo leggibile</summary>
public class PrioritaToStringConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) => value switch
    {
        0 => "Normale",
        1 => "Urgente",
        2 => "Critico",
        _ => "—"
    };

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}

/// <summary>Quantità sotto soglia → rosso, altrimenti nero</summary>
public class SottoSogliaToBrushConverter : IValueConverter
{
    public object Convert(object value, Type t, object p, CultureInfo c) =>
        value is true
            ? new SolidColorBrush(Color.FromRgb(226, 75, 74))
            : new SolidColorBrush(Color.FromRgb(44, 44, 42));

    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}
