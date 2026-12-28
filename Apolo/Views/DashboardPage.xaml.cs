using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using ViewModels;

namespace Apolo.Views
{
    public sealed partial class DashboardPage : Page
    {
        public DashboardViewModel ViewModel => (DashboardViewModel)DataContext;

        public DashboardPage()
        {
            InitializeComponent();
            DataContext = Ioc.Default.GetService<DashboardViewModel>();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e) =>
            await ViewModel.LoadAsync();

        public Brush? GetTrendBrush(string? trend)
        {
            if (!string.IsNullOrEmpty(trend))
            {
                if (trend.Contains('+'))
                    return Application.Current.Resources["SystemFillColorSuccessBrush"] as Brush;
                if (trend.Contains('-'))
                    return Application.Current.Resources["SystemFillColorCriticalBrush"] as Brush;
            }

            return Application.Current.Resources["TextFillColorSecondaryBrush"] as Brush;
        }
    }
}
