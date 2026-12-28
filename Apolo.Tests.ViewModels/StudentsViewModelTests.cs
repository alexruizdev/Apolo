using Apolo.ViewModels;
using Microsoft.EntityFrameworkCore;
using Models;
using Moq;
using Repository;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class StudentsViewModelTests
    {
        private Mock<IStudentRepository> _mockStudentRepo = null!;
        private Mock<IPayerRepository> _mockPayerRepo = null!;
        private StudentsViewModel _viewModel = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;
        private Mock<IUserProfileService> _userProfileMock = null!;

        [TestInitialize]
        public void TestInit()
        {
            _mockStudentRepo = new Mock<IStudentRepository>();
            _mockPayerRepo = new Mock<IPayerRepository>();
            _localizerMock = new Mock<IStringLocalizer>();
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>()))
                .Returns((string key) => key);
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string key, object[] args) => args.Length > 0 ? $"{key}:{string.Join("|", args)}" : key);

            _userProfileMock = new Mock<IUserProfileService>();
            _userProfileMock.Setup(u => u.LoadProfileAsync()).ReturnsAsync(Models.DummyData.Profile());
            _viewModel = new StudentsViewModel(_mockStudentRepo.Object, _mockPayerRepo.Object, _localizerMock.Object, _userProfileMock.Object);
        }

        void VerifyAction(InfoBarType severity, bool isOpen, int studentsCount, int payersCount, bool isBusy = false)
        {
            Assert.HasCount(studentsCount, _viewModel.Students);
            Assert.HasCount(payersCount, _viewModel.Payers);
            Assert.AreEqual(isBusy, _viewModel.IsBusy);
            Assert.AreEqual(isOpen, _viewModel.OpenInfoBar);
            Assert.AreEqual(severity, _viewModel.InfoBarType);
        }

        private static StudentViewModel CreateStudentVm(
            Guid? id = null,
            string? firstName = "New",
            string? lastName = "Student",
            Guid? payerId = null,
            string? payerName = "")
            => new(new StudentSummary(id ?? Guid.Empty, firstName ?? string.Empty, lastName ?? string.Empty, payerId ?? Guid.Empty, payerName ?? string.Empty));

        // Get Student

        [TestMethod]
        public void GetStudent_InvalidId()
        {
            var exception = Assert.Throws<InvalidDataException>(() => _viewModel.GetStudent(Guid.NewGuid()));
            Assert.AreEqual("Student not loaded.", exception.Message);
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
            Assert.IsFalse(_viewModel.OpenInfoBar);
        }

        [TestMethod]
        public void GetStudent()
        {
            var student = CreateStudentVm(Guid.NewGuid(), "First", "Last", Guid.NewGuid(), "Payer");
            _viewModel.Students.Add(student);
            var (_, index) = _viewModel.GetStudent(student.Id);
            Assert.AreEqual("First Last", student.Name);
            Assert.AreEqual(0, index);
            Assert.IsFalse(_viewModel.IsBusy);
            Assert.IsNull(_viewModel.InfoMessage);
        }

        // --- LoadAsync Tests ---

        [TestMethod]
        public async Task LoadAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.LoadAsync();

            VerifyAction(InfoBarType.Warning, isOpen: true, studentsCount: 0, payersCount: 0, isBusy: true);
            _mockPayerRepo.Verify(r => r.GetPayerOptionsAsync(), Times.Never);
            _mockStudentRepo.Verify(r => r.GetSudentsAsync(), Times.Never);
        }

        [TestMethod]
        public async Task LoadAsync_ValidInput_PopulatesStudentAndPayerCollection()
        {
            var firstPayerLoad = new List<PayerOption>
            {
                new(Guid.NewGuid(), "Old Man"),
                new(Guid.NewGuid(), "Old Kid")
            };
            var secondPayerLoad = new List<PayerOption>
            {
                new(Guid.NewGuid(), "New Man"),
                new(Guid.NewGuid(), "New Kid")
            };
            var firstStudentLoad = new List<StudentSummary>
            {
                new(Guid.NewGuid(), "Old", "Human", firstPayerLoad[0].Id, firstPayerLoad[0].FullName),
                new(Guid.NewGuid(), "Old", "Child", firstPayerLoad[1].Id, firstPayerLoad[1].FullName)
            };
            var secondStudentLoad = new List<StudentSummary>
            {
                new(Guid.NewGuid(), "New", "Human", secondPayerLoad[0].Id, secondPayerLoad[0].FullName),
                new(Guid.NewGuid(), "New", "Child", secondPayerLoad[1].Id, secondPayerLoad[1].FullName)
            };

            _mockPayerRepo.SetupSequence(r => r.GetPayerOptionsAsync())
             .ReturnsAsync(firstPayerLoad)
             .ReturnsAsync(secondPayerLoad);

            _mockStudentRepo.SetupSequence(r => r.GetSudentsAsync())
             .ReturnsAsync(firstStudentLoad)
             .ReturnsAsync(secondStudentLoad);

            await _viewModel.LoadAsync(); // test that Students.Clear() is working
            await _viewModel.LoadAsync(); // If LoadAsync is called twice, you should not have duplicate items in your list

            _mockPayerRepo.Verify(r => r.GetPayerOptionsAsync(), Times.Exactly(2));
            _mockStudentRepo.Verify(r => r.GetSudentsAsync(), Times.Exactly(2));

            VerifyAction(InfoBarType.Success, isOpen: true, payersCount: 2, studentsCount: 2);
            var addedStudent = _viewModel.Students.First();
            var addedPayer = _viewModel.Payers.First();
            Assert.AreEqual("New Human", addedStudent.Name);
            Assert.AreEqual("New Man", addedPayer.FullName);
        }

        [TestMethod]
        public async Task LoadAsync_EmptyRepository_ResultingCollectionIsEmpty()
        {
            _mockPayerRepo.SetupSequence(r => r.GetPayerOptionsAsync())
                .ReturnsAsync([]);
            _mockStudentRepo.SetupSequence(r => r.GetSudentsAsync())
                .ReturnsAsync([]);

            await _viewModel.LoadAsync();

            _mockPayerRepo.Verify(r => r.GetPayerOptionsAsync(), Times.Once);
            _mockStudentRepo.Verify(r => r.GetSudentsAsync(), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: true, studentsCount: 0, payersCount: 0);
        }

        // --- AddStudentAsync Tests ---

        [TestMethod]
        public async Task AddStudentAsync_WhenAlreadyBusy()
        {
            _viewModel.IsBusy = true;

            await _viewModel.AddStudentAsync(CreateStudentVm());

            VerifyAction(InfoBarType.Warning, isOpen: true, payersCount: 0, studentsCount: 0, isBusy: true);
            _mockStudentRepo.Verify(r => r.AddAsync(It.IsAny<Student>()), Times.Never);
            _mockPayerRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Never);
        }

        [TestMethod]
        public async Task AddStudentAsync_InvalidInput()
        {
            await _viewModel.AddStudentAsync(CreateStudentVm(firstName: "", lastName: ""));

            VerifyAction(InfoBarType.Warning, isOpen: true, payersCount: 0, studentsCount: 0);
            _mockStudentRepo.Verify(r => r.AddAsync(It.IsAny<Student>()), Times.Never);
            _mockPayerRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Never);
        }

        [TestMethod]
        public async Task AddStudentAsync_WhenPayerRepositoryThrows()
        {
            _mockPayerRepo.Setup(r => r.AddAsync(It.IsAny<Payer>()))
                     .ThrowsAsync(new DbUpdateException("Database connection lost."));

            await _viewModel.AddStudentAsync(CreateStudentVm());

            VerifyAction(InfoBarType.Error, isOpen: true, payersCount: 0, studentsCount: 0);
            _mockPayerRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Once);
            _mockStudentRepo.Verify(r => r.AddAsync(It.IsAny<Student>()), Times.Never);
        }

        [TestMethod]
        public async Task AddStudentAsync_WhenStudentRepositoryThrows()
        {
            var existingPayerId = Guid.NewGuid();
            _viewModel.Payers.Add(new PayerOption(existingPayerId, "Existing Payer"));

            _mockStudentRepo.Setup(r => r.AddAsync(It.IsAny<Student>()))
                     .ThrowsAsync(new DbUpdateException("Database connection lost."));

            await _viewModel.AddStudentAsync(CreateStudentVm(payerId: existingPayerId));

            VerifyAction(InfoBarType.Error, isOpen: true, payersCount: 1, studentsCount: 0);
            _mockPayerRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Never);
            _mockStudentRepo.Verify(r => r.AddAsync(It.IsAny<Student>()), Times.Once);
        }

        [TestMethod]
        public async Task AddStudentAsync_ValidInput_SavesEmptyPayerTrimsAndUpdatesCollection()
        {
            // Act
            await _viewModel.AddStudentAsync(CreateStudentVm(firstName: " New ", lastName: " Student "));

            // Assert
            _mockPayerRepo.Verify(r => r.AddAsync(It.Is<Payer>(p =>
                p.FirstName == "New" &&
                p.LastName == "Student")), Times.Once);
            _mockStudentRepo.Verify(r => r.AddAsync(It.Is<Student>(s =>
                s.FirstName == "New" &&
                s.LastName == "Student")), Times.Once);

            VerifyAction(InfoBarType.Success, isOpen: true, payersCount: 1, studentsCount: 1);
            var addedStudent = _viewModel.Students.First();
            Assert.AreEqual("New", addedStudent.FirstName);
            Assert.AreEqual("Student", addedStudent.LastName);
            Assert.AreNotEqual(Guid.Empty, addedStudent.Id);
            var addedOption = _viewModel.Payers.First();
            Assert.AreEqual("New Student", addedOption.FullName);
            Assert.AreEqual("New Student", addedStudent.PayerName);
        }

        [TestMethod]
        public async Task AddStudentAsync_ValidInput_SavesExistingPayerAndUpdatesCollection()
        {
            var existingPayerId = Guid.NewGuid();
            _viewModel.Payers.Add(new PayerOption(existingPayerId, "Existing Payer"));

            // Act
            await _viewModel.AddStudentAsync(CreateStudentVm(firstName: "New", lastName: "Student", payerId: existingPayerId));

            // Assert
            _mockPayerRepo.Verify(r => r.AddAsync(It.IsAny<Payer>()), Times.Never);
            _mockStudentRepo.Verify(r => r.AddAsync(It.Is<Student>(s =>
                s.FirstName == "New" &&
                s.LastName == "Student" &&
                s.PayerId == existingPayerId)), Times.Once);

            VerifyAction(InfoBarType.Success, isOpen: true, payersCount: 1, studentsCount: 1);
            var addedStudent = _viewModel.Students.First();
            Assert.AreEqual("New", addedStudent.FirstName);
            Assert.AreEqual("Student", addedStudent.LastName);
            Assert.AreEqual("Existing Payer", addedStudent.PayerName);
        }

        // --- DeleteStudentAsync Tests ---

        [TestMethod]
        public async Task DeleteStudentAsync_WhenAlreadyBusy_AbortsAndSetsMessage()
        {
            // Arrange
            _viewModel.IsBusy = true;
            var itemToDelete = CreateStudentVm(Guid.NewGuid(), "Student", "Name", Guid.NewGuid(), "Payer Name");

            // Act
            await _viewModel.DeleteStudentAsync(itemToDelete.Id);

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, studentsCount: 0, payersCount: 0, isBusy: true);
            _mockStudentRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Never);
        }

        [TestMethod]
        public async Task DeleteStudentAsync_WhenDatabaseFails_CatchesExceptionAndLeavesListIntact()
        {
            // Arrange
            var targetId = Guid.NewGuid();
            var itemToDelete = CreateStudentVm(targetId, "Student", "Name", Guid.NewGuid(), "Payer Name");
            _viewModel.Students.Add(itemToDelete);

            _mockStudentRepo.Setup(r => r.DeleteAsync(targetId))
                     .ThrowsAsync(new DbUpdateException("Constraint failed"));

            // Act
            await _viewModel.DeleteStudentAsync(targetId);

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, payersCount: 0, studentsCount: 1);
            _mockStudentRepo.Verify(r => r.DeleteAsync(It.IsAny<Guid>()), Times.Once);
        }

        [TestMethod]
        public async Task DeleteStudentAsync_Valid_DeletesFromDatabaseAndRemovesFromUI()
        {
            // Arrange
            var payer = new PayerOption(Guid.NewGuid(), "Payer Name");
            var targetId = Guid.NewGuid();
            var itemToDelete = CreateStudentVm(targetId, "Student", "Name", payer.Id, payer.FullName);
            var itemToKeep = CreateStudentVm(Guid.NewGuid(), "Keep", "Student", payer.Id, payer.FullName);

            _viewModel.Students.Add(itemToDelete);
            _viewModel.Students.Add(itemToKeep);
            _viewModel.Payers.Add(payer);

            // Act
            await _viewModel.DeleteStudentAsync(targetId);

            // Assert
            _mockStudentRepo.Verify(r => r.DeleteAsync(targetId), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: true, studentsCount: 1, payersCount: 1);
            Assert.AreEqual("Keep Student", _viewModel.Students[0].Name);
        }

        // --- UpdateStudentAsync Tests ---

        [TestMethod]
        public async Task UpdateStudentAsync_WhenAlreadyBusy_AbortsAndSetsMessage()
        {
            // Arrange
            _viewModel.IsBusy = true;

            // Act
            await _viewModel.UpdateStudentAsync(CreateStudentVm(Guid.NewGuid(), "Student", "Name", Guid.NewGuid()));

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, payersCount: 0, studentsCount: 0, isBusy: true);
            _mockStudentRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(),
                It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdateStudentAsync_InvalidInput()
        {
            // Arrange
            _viewModel.IsBusy = false;

            // Act
            await _viewModel.UpdateStudentAsync(CreateStudentVm(Guid.NewGuid(), "", "", Guid.NewGuid()));

            // Assert
            VerifyAction(InfoBarType.Warning, isOpen: true, payersCount: 0, studentsCount: 0);
            _mockStudentRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(),
                It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdateStudentAsync_MissingPayer_SetsWarningAndAborts()
        {
            await _viewModel.UpdateStudentAsync(CreateStudentVm(Guid.NewGuid(), "First", "Last", Guid.Empty));

            VerifyAction(InfoBarType.Warning, isOpen: true, payersCount: 0, studentsCount: 0);
            _mockStudentRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(),
                It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdateStudentAsync_WhenDatabaseFails_CatchesException()
        {
            // Arrange
            var p1 = new PayerOption(Guid.NewGuid(), "Payer Name");
            var p2 = new PayerOption(Guid.NewGuid(), "Other Payer");
            var targetId = Guid.NewGuid();
            var originalItem = CreateStudentVm(targetId, "Update", "Student", p1.Id, p1.FullName);
            var unrelatedItem = CreateStudentVm(Guid.NewGuid(), "Keep", "Student", p1.Id, p1.FullName);

            _viewModel.Students.Add(originalItem);
            _viewModel.Students.Add(unrelatedItem);
            _viewModel.Payers.Add(p1);
            _viewModel.Payers.Add(p2);

            _mockStudentRepo.Setup(r => r.UpdateAsync(targetId, p2.Id, "Student", "Name"))
                     .ThrowsAsync(new DbUpdateException("Update failed due to lock."));

            // Act
            await _viewModel.UpdateStudentAsync(CreateStudentVm(targetId, "Student", "Name", p2.Id));

            // Assert
            VerifyAction(InfoBarType.Error, isOpen: true, payersCount: 2, studentsCount: 2);
            _mockStudentRepo.Verify(r => r.UpdateAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(),
                It.IsAny<string>()), Times.Once);
        }

        [TestMethod]
        public async Task UpdateStudentAsync_HappyPath_UpdatesDatabaseAndUIItem()
        {
            // Arrange
            var p1 = new PayerOption(Guid.NewGuid(), "Payer Name");
            var p2 = new PayerOption(Guid.NewGuid(), "Other Payer");
            var targetId = Guid.NewGuid();
            var originalItem = CreateStudentVm(targetId, "Update", "Student", p1.Id, p1.FullName);
            var unrelatedItem = CreateStudentVm(Guid.NewGuid(), "Keep", "Student", p1.Id, p1.FullName);

            _viewModel.Students.Add(originalItem);
            _viewModel.Students.Add(unrelatedItem);
            _viewModel.Payers.Add(p1);
            _viewModel.Payers.Add(p2);

            // Act
            await _viewModel.UpdateStudentAsync(CreateStudentVm(targetId, " New ", " Name ", p2.Id));

            // Assert
            _mockStudentRepo.Verify(r => r.UpdateAsync(targetId, p2.Id, "New", "Name"), Times.Once);
            VerifyAction(InfoBarType.Success, isOpen: true, studentsCount: 2, payersCount: 2);

            var updatedItem = _viewModel.Students[0];
            Assert.AreEqual("New Name", updatedItem.Name);
            Assert.AreEqual(p2.Id, updatedItem.PayerId);
            Assert.AreEqual(p2.FullName, updatedItem.PayerName);

            // Unrelated item should be untouched
            Assert.AreEqual("Keep Student", _viewModel.Students[1].Name);
        }
    }
}
