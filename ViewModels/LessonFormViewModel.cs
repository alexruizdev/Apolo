using CommunityToolkit.Mvvm.ComponentModel;
using Models;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace ViewModels
{
    public partial class LessonFormViewModel : BaseFormViewModel
    {
        private readonly Func<List<Guid>, Task<IEnumerable<SpecificationOption>>>? _getSpecificationsAsync;

        public ObservableCollection<SpecificationOption> Specifications { get; } = [];

        [ObservableProperty] private LessonViewModel _lesson;
        [ObservableProperty] private SpecificationOption? _selectedSpecification;
        [ObservableProperty] private bool _isSpecificationEnabled;

        public LessonFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<StudentOption> students,
            IEnumerable<ServiceSummary> services,
            Func<List<Guid>, Task<IEnumerable<SpecificationOption>>>? getSpecificationsAsync = null)
            : base(stringLocalizer, userProfileService, students, services, editMode: false)
        {
            _getSpecificationsAsync = getSpecificationsAsync;
            _editTitle = ResourceKeys.Lessons.EditTitle;
            _newTitle = ResourceKeys.Lessons.NewTitle;

            Lesson = new LessonViewModel(Helper.NewLesson())
            {
                TravelAllowance = Profile.TravelAllowance,
                WeekendFee = Profile.WeekendFee,
                PriceRounding = Profile.PriceRounding
            };

            _isUpdating = true;
            try
            {
                if (Services.Count > 0)
                {
                    SelectedService = Services[0];
                    UpdateServiceDerivedFields(null);
                }
            }
            finally
            {
                _isUpdating = false;
            }

            UpdatePriceHeader();
            ValidateForm();
        }

        public LessonFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<StudentOption> students,
            IEnumerable<ServiceSummary> services,
            LessonSummary lesson,
            Func<List<Guid>, Task<IEnumerable<SpecificationOption>>>? getSpecificationsAsync = null)
            : base(stringLocalizer, userProfileService, students, services, editMode: true)
        {
            _getSpecificationsAsync = getSpecificationsAsync;
            _editTitle = ResourceKeys.Lessons.EditTitle;
            _newTitle = ResourceKeys.Lessons.NewTitle;
            Lesson = new LessonViewModel(lesson);

            UpdatePriceHeader();
            ValidateForm();
        }

        public LessonFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<StudentOption> students,
            IEnumerable<ServiceSummary> services,
            LessonViewModel lesson,
            Func<List<Guid>, Task<IEnumerable<SpecificationOption>>>? getSpecificationsAsync = null)
            : this(stringLocalizer, userProfileService, students, services, lesson.ToSummary(), getSpecificationsAsync)
        {
        }

        public LessonFormViewModel(
            IStringLocalizer stringLocalizer,
            IUserProfileService userProfileService,
            IEnumerable<StudentOption> students,
            IEnumerable<ServiceSummary> services,
            SpecificationSummary spec,
            Func<List<Guid>, Task<IEnumerable<SpecificationOption>>>? getSpecificationsAsync = null)
            : base(stringLocalizer, userProfileService, students, services, editMode: false)
        {
            _getSpecificationsAsync = getSpecificationsAsync;
            _editTitle = ResourceKeys.Lessons.EditTitle;
            _newTitle = ResourceKeys.Lessons.NewTitle;

            Lesson = new LessonViewModel(Helper.NewLesson(spec))
            {
                TravelAllowance = Profile.TravelAllowance,
                WeekendFee = Profile.WeekendFee,
                PriceRounding = Profile.PriceRounding
            };

            _isUpdating = true;
            try
            {
                SelectedStudent = Students.FirstOrDefault(s => s.Id == spec.StudentId);
                SelectedService = Services.FirstOrDefault(s => s.Id == spec.ServiceId);
                StudentSearchText = spec.StudentName;
                if (SelectedStudent != null)
                {
                    Lesson.StudentId = SelectedStudent.Id;
                    Lesson.StudentName = SelectedStudent.FullName;
                }
            }
            finally
            {
                _isUpdating = false;
            }

            UpdatePriceHeader();
            ValidateForm();
        }

        // --- CASCADING LOGIC ---

        partial void OnLessonChanged(LessonViewModel? oldValue, LessonViewModel newValue)
        {
            if (oldValue != null)
                oldValue.PropertyChanged -= OnLessonPropertyChanged;
            if (newValue != null)
            {
                newValue.PropertyChanged += OnLessonPropertyChanged;
                UpdatePriceHeader();
            }
        }

        private void OnLessonPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_isUpdating) return;

            switch (e.PropertyName)
            {
                case nameof(LessonViewModel.IsPricePerHour):
                    UpdatePriceHeader();
                    ValidateForm();
                    break;

                case nameof(LessonViewModel.Name):
                case nameof(LessonViewModel.BasePrice):
                case nameof(LessonViewModel.DurationMinutes):
                    ValidateForm();
                    break;

                case nameof(LessonViewModel.FinalPrice):
                    // Validity didn't change, but title price needs update
                    UpdateTitle(!IsPrimaryButtonEnabled);
                    break;
            }
        }

        override public void ValidateItem(ref List<string> errors)
        {
            if (Lesson != null)
            {
                errors.AddRange(Lesson.Validate(_loc));
            }
        }

        override protected void UpdatePriceHeader()
        {
            if (Lesson == null) return;

            PriceHeader = Lesson.IsPricePerHour
                ? _loc.Get(ResourceKeys.Common.PricePerHour)
                : _loc.Get(ResourceKeys.Common.Price);
        }

        protected override async Task OnStudentChangedAsync(StudentOption? value)
        {
            if (value != null)
            {
                Lesson.StudentId = value.Id;
                Lesson.StudentName = value.FullName;
            }
            else
            {
                Lesson.StudentId = Guid.Empty;
                Lesson.StudentName = string.Empty;
            }

            Specifications.Clear();

            if (value == null)
            {
                IsSpecificationEnabled = false;
                if (!_isUpdating)
                {
                    ValidateForm();
                }
                return;
            }

            if (_getSpecificationsAsync != null)
            {
                try
                {
                    var ids = new List<Guid> { value.Id };
                    var specs = await _getSpecificationsAsync(ids);
                    foreach (var spec in specs)
                    {
                        Specifications.Add(spec);
                    }
                    IsSpecificationEnabled = Specifications.Count > 0;
                }
                catch
                {
                    IsSpecificationEnabled = false;
                }
            }

            if (!_isUpdating)
            {
                ValidateForm();
            }
        }

        protected override void OnServiceChangedCore(ServiceSummary? value)
        {
            SelectedSpecification = null;
        }

        partial void OnSelectedSpecificationChanged(SpecificationOption? value)
        {
            if (value == null) return;

            _isUpdating = true;
            try
            {
                SelectedService = Services.FirstOrDefault(x => x.Id == value.ServiceId);
                Lesson.DurationMinutes = value.DurationMinutes ?? 0;
                Lesson.IsOnline = value.IsOnline;
                Lesson.IsWeekendOrHoliday = value.IsWeekend;
                UpdateServiceDerivedFields(value.Price);
            }
            finally
            {
                _isUpdating = false;
            }

            UpdatePriceHeader();
            ValidateForm();
        }

        override protected void UpdateServiceDerivedFields(decimal? forcedPrice)
        {
            if (SelectedService is ServiceSummary s)
            {
                Lesson.Name = s.Name;
                Lesson.BasePrice = forcedPrice ?? s.Price;

                Lesson.IsPricePerHour = s.IsPricePerHour;
                if (s.IsPricePerHour && Lesson.DurationMinutes <= 0)
                {
                    Lesson.DurationMinutes = 60;
                }
            }
            else
            {
                Lesson.Name = string.Empty;
                Lesson.BasePrice = 0;
                Lesson.IsPricePerHour = false;
            }
        }

        override protected decimal GetFinalPrice() => Lesson?.FinalPrice ?? 0;
    }
}
