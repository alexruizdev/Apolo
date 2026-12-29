using Microsoft.UI.Xaml.Data;
using System;

namespace Apolo.Converters
{
    public sealed class DecimalToDoubleConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object parameter, string language)
        {
            if (value is null) return double.NaN;
            if (value is decimal d) return (double)d;
            if (value is int i) return (double)i;
            if (value is double dbl) return dbl;
            return 0d;
        }

        public object? ConvertBack(object? value, Type targetType, object parameter, string language)
        {
            bool isNullable = Nullable.GetUnderlyingType(targetType) != null;
            Type underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;

            if (value is double d && !double.IsNaN(d) && !double.IsInfinity(d))
            {
                if (underlying == typeof(int))
                    return (int)Math.Round(d);
                return (decimal)d;
            }

            if (isNullable)
                return null;
            if (underlying == typeof(int))
                return 0;
            return 0m;
        }
    }
}
