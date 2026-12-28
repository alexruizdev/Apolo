using Apolo.Controls;
using Apolo.Services;
using Apolo.ViewModels;
using CommunityToolkit.Mvvm.DependencyInjection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Navigation;
using Models;
using System;
using ViewModels;

namespace Apolo.Views
{
    public sealed partial class LessonsPage : Page
    {
        public static bool Not(bool value) => !value;

        public LessonsViewModel ViewModel => (LessonsViewModel)DataContext;
        public LessonsPage()
        {
            InitializeComponent();
            DataContext = Ioc.Default.GetService<LessonsViewModel>();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e) =>
            await ViewModel.LoadAsync();

        private async void NewLesson_Click(object sender, RoutedEventArgs e)
        {
            var formControl = new LessonFormDialog(ViewModel);

            var dialog = new ContentDialog()
            {
                PrimaryButtonText = Loc.Buttons_Create,
                CloseButtonText = Loc.Buttons_Cancel,
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = Content.XamlRoot
            };

            Binding operationsBinding = new()
            {
                Source = formControl.ViewModel,
                Path = new PropertyPath("IsPrimaryButtonEnabled"),
                Mode = BindingMode.OneWay
            };
            BindingOperations.SetBinding(dialog, ContentDialog.IsPrimaryButtonEnabledProperty, operationsBinding);

            Binding dynamicTitleBinding = new()
            {
                Source = formControl.ViewModel,
                Path = new PropertyPath("DialogTitle"),
                Mode = BindingMode.OneWay
            };
            BindingOperations.SetBinding(dialog, ContentDialog.TitleProperty, dynamicTitleBinding);

            dialog.Content = formControl;

            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                await ViewModel.AddLessonAsync(formControl.ViewModel.Lesson);
            }

        }

        private async void DeleteLesson_Click(object sender, RoutedEventArgs e)
        {
            Guid? id = await ConfirmationDialog.ConfirmMenuItemAction(sender, Loc.Action_DeleteLesson);
            if (id is not null)
                await ViewModel.DeleteLessonAsync(id.Value);

        }

        private async void ChangePayment_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not FrameworkElement element || element.DataContext is not LessonViewModel row) return;
            await ViewModel.ChangePayment(row.Id);
        }

        private async void EditLesson_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not MenuFlyoutItem b || b.DataContext is not LessonViewModel row) return;

            var formControl = new LessonFormDialog(ViewModel, row);

            var dialog = new ContentDialog()
            {
                PrimaryButtonText = Loc.Buttons_Edit,
                CloseButtonText = Loc.Buttons_Cancel,
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = Content.XamlRoot
            };

            Binding operationsBinding = new()
            {
                Source = formControl.ViewModel,
                Path = new PropertyPath("IsPrimaryButtonEnabled"),
                Mode = BindingMode.OneWay
            };
            BindingOperations.SetBinding(dialog, ContentDialog.IsPrimaryButtonEnabledProperty, operationsBinding);

            Binding dynamicTitleBinding = new()
            {
                Source = formControl.ViewModel,
                Path = new PropertyPath("DialogTitle"),
                Mode = BindingMode.OneWay
            };
            BindingOperations.SetBinding(dialog, ContentDialog.TitleProperty, dynamicTitleBinding);

            dialog.Content = formControl;

            var result = await dialog.ShowAsync();
            if (result == ContentDialogResult.Primary)
            {
                await ViewModel.UpdateLessonAsync(formControl.ViewModel.Lesson);
            }

        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);

            // Call the refresh method on your ViewModel
            if (ViewModel != null)
            {
                await ViewModel.RefreshProfileAsync();
            }
        }

        private void InvoiceLink_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is LessonViewModel clickedLesson)
            {
                if (clickedLesson.BillingDocumentId == null) return;

                if (App.Current is App app && app.MainWindow is MainWindow mainWindow)
                {
                    mainWindow.NavigateToInvoice(clickedLesson.BillingDocumentId.Value, "document");
                }
            }
        }
    }
}
