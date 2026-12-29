using Microsoft.UI.Xaml.Data;
using System;

namespace Apolo.Converters
{
    public sealed class DateOnlyToDateTimeOffsetConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object parameter, string language)
        {
            if (value is DateOnly d)
            {
                return (DateTimeOffset?)new DateTimeOffset(d.ToDateTime(TimeOnly.MinValue));
            }
            if (value is DateTime dt)
            {
                return (DateTimeOffset?)new DateTimeOffset(dt);
            }
            return null;
        }

        public object? ConvertBack(object? value, Type targetType, object parameter, string language)
        {
            if (value is DateTimeOffset dto)
            {
                return DateOnly.FromDateTime(dto.DateTime);
            }
            if (value is DateTime dt)
            {
                return DateOnly.FromDateTime(dt);
            }
            if (targetType == typeof(DateOnly?))
            {
                return null;
            }
            return DateOnly.FromDateTime(DateTime.Today);
        }
    }
}

