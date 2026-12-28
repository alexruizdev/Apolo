using CommunityToolkit.Mvvm.Input;
using Microsoft.EntityFrameworkCore;
using Models;
using Repository;
using System.Collections.ObjectModel;
using ViewModels;

namespace Apolo.ViewModels
{
    public partial class StudentsViewModel(IStudentRepository studentRepository, IPayerRepository payerRepository, IStringLocalizer stringLocalizer, IUserProfileService userProfileService) : BaseViewModel(stringLocalizer, userProfileService)
    {
        readonly IStudentRepository _studentRepository = studentRepository;
        readonly IPayerRepository _payerRepository = payerRepository;

        public ObservableCollection<StudentViewModel> Students { get; } = [];
        public ObservableCollection<PayerOption> Payers { get; } = [];

        public (StudentViewModel value, int index) GetStudent(Guid id)
        {
            var student = Students.FirstOrDefault(s => s.Id == id);
            if (student is null)
            {
                SetExitFunction();
                throw new InvalidDataException("Student not loaded.");
            }
            return (student, Students.IndexOf(student));
        }

        [RelayCommand]
        public async Task LoadAsync()
        {
            if (!SetEnterFunction(ResourceKeys.Students.LoadError)) return;

            // Payer options
            var payerItems = await _payerRepository.GetPayerOptionsAsync();

            Payers.Clear();
            foreach (var p in payerItems) Payers.Add(p);

            // Students
            var studentItems = await _studentRepository.GetSudentsAsync();
            Students.Clear();
            foreach (var s in studentItems) Students.Add(new StudentViewModel(s));

            SetExitFunction($"{_loc.Get(ResourceKeys.Students.LoadSuccess, Students.Count)}.", InfoBarType.Success);
        }

        public async Task AddStudentAsync(StudentViewModel s)
        {
            if (!SetEnterFunction(ResourceKeys.Students.AddError)) return;

            var errors = s.Validate(_loc);
            if (errors.Count > 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Warning);
                return;
            }

            s.TrimFields();

            try
            {
                string additionalMessage = string.Empty;
                // Create a payer if not selected
                if (s.PayerId == Guid.Empty)
                {
                    var payer = new Payer
                    {
                        FirstName = s.FirstName,
                        LastName = s.LastName
                    };

                    await _payerRepository.AddAsync(payer);
                    Payers.Add(Helper.ConvertToPayerOption(payer));
                    s.PayerId = payer.Id;
                    additionalMessage = $" {_loc.Get(ResourceKeys.Students.AddExtra)}.";
                }

                // Create student
                var entity = s.ToEntity();
                await _studentRepository.AddAsync(entity);

                s.Id = entity.Id;
                s.PayerName = Payers.First(p => p.Id == s.PayerId).FullName;
                Students.Add(s);
                SetExitFunction($"{_loc.Get(ResourceKeys.Students.AddSuccess, entity.FullName)}.{additionalMessage}", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        [RelayCommand]
        public async Task DeleteStudentAsync(Guid id)
        {
            if (!SetEnterFunction(ResourceKeys.Students.DeleteError)) return;

            var (oldStudent, _) = GetStudent(id);

            try
            {
                await _studentRepository.DeleteAsync(id);

                Students.Remove(oldStudent);
                SetExitFunction($"{_loc.Get(ResourceKeys.Students.DeleteSuccess, oldStudent.Name)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }

        public async Task UpdateStudentAsync(StudentViewModel s)
        {
            if (!SetEnterFunction(ResourceKeys.Students.EditError)) return;

            var errors = s.Validate(_loc, isEditMode: true);
            if (errors.Count > 0)
            {
                SetExitFunction(string.Join(Environment.NewLine, errors), InfoBarType.Warning);
                return;
            }

            s.TrimFields();
            var (oldStudent, _) = GetStudent(s.Id);
            var oldName = oldStudent.Name;

            try
            {
                await _studentRepository.UpdateAsync(s.Id, s.PayerId, s.FirstName, s.LastName);

                s.PayerName = Payers.First(p => p.Id == s.PayerId).FullName;
                oldStudent.UpdateFrom(s);
                SetExitFunction($"{_loc.Get(ResourceKeys.Students.EditSuccess, oldName)}.", InfoBarType.Success);
            }
            catch (DbUpdateException ex)
            {
                SetExitFunction(ex.Message, InfoBarType.Error);
            }
        }
    }
}
