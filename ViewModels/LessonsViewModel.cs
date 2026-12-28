using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Models;
using Repository;
using System.Collections.ObjectModel;
using ViewModels;

namespace Apolo.ViewModels
{
    public partial class LessonsViewModel : LessonsBaseViewModel
    {
        readonly ISpecificationRepository _specificationRepository;

        public ObservableCollection<LessonViewModel> Lessons { get; } = [];

        // Filter
        [ObservableProperty] private string _filterStudentName = string.Empty;
        [ObservableProperty] private string _filterPayerName = string.Empty;
        [ObservableProperty] private int _selectedPaymentStatusIndex = 0; // 0 = All, 1 = Paid, 2 = Unpaid
        [ObservableProperty] private DateTimeOffset? _filterStartDate;
        [ObservableProperty] private DateTimeOffset? _filterEndDate;
        [ObservableProperty] private bool _areFiltersActive;
        [ObservableProperty] private bool _isFilterPanelOpen;
        public bool CheckFilters =>
            !string.IsNullOrWhiteSpace(FilterStudentName) ||
            !string.IsNullOrWhiteSpace(FilterPayerName) ||
            SelectedPaymentStatusIndex != 0 ||
            FilterStartDate.HasValue ||
            FilterEndDate.HasValue;

        public LessonsViewModel(ILessonRepository lessonRepository, IStudentRepository studentRepository, 
            IServiceRepository serviceRepository, ISpecificationRepository specificationRepository, IUserProfileService userProfile,
            IStringLocalizer stringLocalizer)
            : base(lessonRepository, studentRepository, serviceRepository, stringLocalizer, userProfile)
        {
            _specificationRepository = specificationRepository;
            FilterStartDate = DateTimeOffset.Now.AddMonths(-2);
        }

        [RelayCommand]
        public override async Task LoadAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Lessons.LoadError)) return;

            await base.LoadAsync();

            // Filters

            // 1. Map ComboBox Index (0=All, 1=Paid, 2=Unpaid) to nullable bool
            bool? repoIsPaid = SelectedPaymentStatusIndex switch
            {
                1 => true,
                2 => false,
                _ => null
            };

            // 2. Map DateTimeOffset? from WinUI DatePickers to EF-friendly DateOnly?
            DateOnly? repoStartDate = FilterStartDate.HasValue
                ? DateOnly.FromDateTime(FilterStartDate.Value.DateTime)
                : null;

            DateOnly? repoEndDate = FilterEndDate.HasValue
                ? DateOnly.FromDateTime(FilterEndDate.Value.DateTime)
                : null;

            var items = await _lessonRepository.GetLessonsAsync(
                FilterStudentName,
                FilterPayerName,
                repoIsPaid,
                repoStartDate,
                repoEndDate);

            Lessons.Clear();
            foreach (var item in items) Lessons.Add(new LessonViewModel(item));

            AreFiltersActive = CheckFilters;

            SetExitFunction($"{_loc.Get(ResourceKeys.Lessons.LoadSuccess, Lessons.Count)}.", InfoBarType.Success);
        }

        public LessonViewModel GetLesson(Guid id) 
        {
            var lesson = Lessons.FirstOrDefault(l => l.Id == id);
            if (lesson is null)
            {
                SetExitFunction();
                throw new InvalidDataException(_loc.Get(ResourceKeys.Common.LessonNotLoaded));
            }
            return lesson;
        }

        public async Task ChangePayment(Guid id)
        {
            if (!SetEnterFunction(ResourceKeys.Common.ChangePaymentError)) return;

            var item = GetLesson(id);
            try
            {
                await _lessonRepository.UpdateLessonsPayment([id], !item.IsPaid);
                item.ChangePayment();

                if (item.IsPaid)
                    SetExitFunction($"{_loc.Get(ResourceKeys.Common.MarkPaid, item.Name)}.", InfoBarType.Success);
                else
                    SetExitFunction($"{_loc.Get(ResourceKeys.Common.MarkUnpaid, item.Name)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public async Task DeleteLessonAsync(Guid id)
        {
            if (!SetEnterFunction(ResourceKeys.Lessons.DeleteError)) return;
            var oldItem = GetLesson(id);

            var errors = oldItem.IsDeletable(_loc);
            if (errors.Count != 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Error);
                return;
            }

            try
            {
                await _lessonRepository.DeleteAsync(id);
                Lessons.Remove(oldItem);
                SetExitFunction($"{_loc.Get(ResourceKeys.Lessons.DeleteSuccess, oldItem.Name, oldItem.StudentName)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public override async Task AddLessonAsync(LessonViewModel l)
        {
            await base.AddLessonAsync(l);

            // Add to UI
            if (InfoBarType == InfoBarType.Success)
            {
                Lessons.Insert(0, l);
            }
        }

        public override async Task UpdateLessonAsync(LessonViewModel l)
        {
            if (!SetEnterFunction(ResourceKeys.Lessons.EditError)) return;

            var lesson = GetLesson(l.Id);

            // Check if lesson can be edit
            var errors = l.IsEditable(_loc);
            if (errors.Count != 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Warning);
                return;
            }

            try
            {
                await _lessonRepository.UpdateLesson(l.GetLesson());

                if (!ReferenceEquals(lesson, l))
                    lesson.UpdateFrom(l);

                SetExitFunction($"{_loc.Get(ResourceKeys.Lessons.EditSuccess, l.Name)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public override async Task<IEnumerable<SpecificationOption>> GetSpecificationOptionsAsync(List<Guid> studentsIds)
        {
            return await _specificationRepository.GetSpecificationsForStudentAsync(studentsIds);
        }

        [RelayCommand]
        public async Task ClearFiltersAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Lessons.ClearFiltersError)) return;

            FilterStudentName = string.Empty;
            FilterPayerName = string.Empty;
            SelectedPaymentStatusIndex = 0;
            FilterStartDate = null;
            FilterEndDate = null;

            SetExitFunction();

            await LoadAsync();
        }
    }
}
