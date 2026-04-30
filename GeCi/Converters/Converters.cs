using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace GeCi.Converters;

public class IndexToFontSizeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not int index || parameter is not string param) return 28.0;

        var parts = param.Split('|');
        if (parts.Length < 2) return 28.0;

        if (!int.TryParse(parts[0], out var currentIndex)) return 28.0;
        if (!int.TryParse(parts[1], out var itemIndex)) return 28.0;

        var diff = Math.Abs(itemIndex - currentIndex);
        return diff switch
        {
            0 => 34.0,
            1 => 28.0,
            2 => 24.0,
            _ => 22.0
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class IndexToOpacityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not int index || parameter is not string param) return 0.4;

        var parts = param.Split('|');
        if (parts.Length < 2) return 0.4;

        if (!int.TryParse(parts[0], out var currentIndex)) return 0.4;
        if (!int.TryParse(parts[1], out var itemIndex)) return 0.4;

        var diff = Math.Abs(itemIndex - currentIndex);
        return diff switch
        {
            0 => 1.0,
            1 => 0.7,
            2 => 0.5,
            _ => 0.3
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class IndexToFontWeightConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not int index || parameter is not string param) return FontWeights.Normal;

        var parts = param.Split('|');
        if (parts.Length < 2) return FontWeights.Normal;

        if (!int.TryParse(parts[0], out var currentIndex)) return FontWeights.Normal;
        if (!int.TryParse(parts[1], out var itemIndex)) return FontWeights.Normal;

        return itemIndex == currentIndex ? FontWeights.Bold : FontWeights.Normal;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class IndexToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not int index || parameter is not string param) return Colors.White;

        var parts = param.Split('|');
        if (parts.Length < 2) return Colors.White;

        if (!int.TryParse(parts[0], out var currentIndex)) return Colors.White;
        if (!int.TryParse(parts[1], out var itemIndex)) return Colors.White;

        return itemIndex == currentIndex ? Colors.White : Color.FromArgb(180, 255, 255, 255);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class MultiValueFontSizeConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] == DependencyProperty.UnsetValue || values[1] == DependencyProperty.UnsetValue)
            return 28.0;

        if (values[0] is not int currentIndex || values[1] is not int itemIndex)
            return 28.0;

        var diff = Math.Abs(itemIndex - currentIndex);
        return diff switch
        {
            0 => 34.0,
            1 => 28.0,
            2 => 24.0,
            _ => 22.0
        };
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class MultiValueOpacityConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] == DependencyProperty.UnsetValue || values[1] == DependencyProperty.UnsetValue)
            return 0.4;

        if (values[0] is not int currentIndex || values[1] is not int itemIndex)
            return 0.4;

        var diff = Math.Abs(itemIndex - currentIndex);
        return diff switch
        {
            0 => 1.0,
            1 => 0.7,
            2 => 0.5,
            _ => 0.3
        };
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class MultiValueFontWeightConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] == DependencyProperty.UnsetValue || values[1] == DependencyProperty.UnsetValue)
            return FontWeights.Normal;

        if (values[0] is not int currentIndex || values[1] is not int itemIndex)
            return FontWeights.Normal;

        return itemIndex == currentIndex ? FontWeights.Bold : FontWeights.Normal;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class MultiValueColorConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] == DependencyProperty.UnsetValue || values[1] == DependencyProperty.UnsetValue)
            return new SolidColorBrush(Color.FromArgb(180, 255, 255, 255));

        if (values[0] is not int currentIndex || values[1] is not int itemIndex)
            return new SolidColorBrush(Color.FromArgb(180, 255, 255, 255));

        return itemIndex == currentIndex
            ? new SolidColorBrush(Colors.White)
            : new SolidColorBrush(Color.FromArgb(180, 255, 255, 255));
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class MultiValueScaleConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] == DependencyProperty.UnsetValue || values[1] == DependencyProperty.UnsetValue)
            return 1.0;

        if (values[0] is not int currentIndex || values[1] is not int itemIndex)
            return 1.0;

        return itemIndex == currentIndex ? 1.05 : 1.0;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class ProgressToWidthConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2 || values[0] == DependencyProperty.UnsetValue || values[1] == DependencyProperty.UnsetValue)
            return 0.0;

        if (values[0] is not double progress || values[1] is not double maxWidth)
            return 0.0;

        return progress * maxWidth;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class BoolToOpacityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? 1.0 : 0.0;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

public class StringToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return string.IsNullOrEmpty(value as string) ? Visibility.Collapsed : Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
