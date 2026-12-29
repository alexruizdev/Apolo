using System;
using Apolo.Services;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.UI.Xaml.Data;
using Models;

namespace Apolo.Converters
{
    public sealed class DecimalToCurrencyConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            var profileService = Ioc.Default.GetService<IUserProfileService>();
            var currencyCode = profileService is UserProfileService concrete
                ? concrete.CurrentProfile.Currency
                : CurrencyHelper.DefaultCurrencyCode;

            if (value is decimal d)
                return CurrencyHelper.Format(d, currencyCode);
            if (value is double db)
                return CurrencyHelper.Format(db, currencyCode);
            if (value is float f)
                return CurrencyHelper.Format((decimal)f, currencyCode);
            return value?.ToString() ?? string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotSupportedException();
        }
    }
}
