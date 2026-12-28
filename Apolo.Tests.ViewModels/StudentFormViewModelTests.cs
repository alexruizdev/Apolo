using Models;
using Moq;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class StudentFormViewModelTests
    {
        private Mock<IUserProfileService> _mockUserProfileService = null!;
        private Mock<IStringLocalizer> _localizerMock = null!;

        [TestInitialize]
        public void TestInit()
        {
            _mockUserProfileService = new Mock<IUserProfileService>();
            _mockUserProfileService.Setup(u => u.LoadProfileAsync()).ReturnsAsync(DummyData.Profile());

            _localizerMock = new Mock<IStringLocalizer>();
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>()))
                .Returns((string key) => key);
            _localizerMock
                .Setup(l => l.Get(It.IsAny<string>(), It.IsAny<object[]>()))
                .Returns((string key, object[] args) => args.Length > 0 ? $"{key}:{string.Join("|", args)}" : key);
        }

        [TestMethod]
        public void CreateMode_AllowsNullPayerAndSupportsSelectingAndClearingPayer()
        {
            var payerOption = new PayerOption(Guid.NewGuid(), "Alice Smith");
            var form = new StudentFormViewModel(
                [payerOption],
                _localizerMock.Object,
                _mockUserProfileService.Object);

            Assert.IsFalse(form.IsEditMode);
            Assert.IsTrue(form.IsCreateMode);
            Assert.AreEqual(ResourceKeys.Students.NewTitle, form.DialogTitle);
            Assert.IsFalse(form.IsPrimaryButtonEnabled);

            form.Student.FirstName = "Bob";
            Assert.IsTrue(form.IsPrimaryButtonEnabled);
            Assert.AreEqual(Guid.Empty, form.Student.PayerId);

            form.SelectedPayer = payerOption;
            Assert.AreEqual(payerOption.Id, form.Student.PayerId);
            Assert.AreEqual("Alice Smith", form.Student.PayerName);
            Assert.IsTrue(form.IsPrimaryButtonEnabled);

            form.ClearPayerCommand.Execute(null);
            Assert.IsNull(form.SelectedPayer);
            Assert.AreEqual(Guid.Empty, form.Student.PayerId);
            Assert.AreEqual(string.Empty, form.Student.PayerName);
            Assert.IsTrue(form.IsPrimaryButtonEnabled);
        }

        [TestMethod]
        public void EditMode_PreselectsPayerAndRequiresPayerSelection()
        {
            var p1 = new PayerOption(Guid.NewGuid(), "Payer One");
            var p2 = new PayerOption(Guid.NewGuid(), "Payer Two");
            var original = new StudentViewModel(new StudentSummary(
                Guid.NewGuid(),
                "Bob",
                "Jones",
                p1.Id,
                p1.FullName));

            var form = new StudentFormViewModel(
                [p1, p2],
                original,
                _localizerMock.Object,
                _mockUserProfileService.Object);

            Assert.IsTrue(form.IsEditMode);
            Assert.IsFalse(form.IsCreateMode);
            Assert.AreEqual(ResourceKeys.Students.EditTitle, form.DialogTitle);
            Assert.AreSame(p1, form.SelectedPayer);
            Assert.IsTrue(form.IsPrimaryButtonEnabled);

            form.ClearPayerCommand.Execute(null);
            Assert.IsFalse(form.IsPrimaryButtonEnabled);
            Assert.IsTrue(form.OpenInfoBar);
            Assert.Contains(ResourceKeys.Students.SelectPayerValidation, form.InfoMessage!);

            form.SelectedPayer = p2;
            Assert.IsTrue(form.IsPrimaryButtonEnabled);
            Assert.IsFalse(form.OpenInfoBar);
            Assert.AreEqual(p2.Id, form.Student.PayerId);
            Assert.AreEqual("Bob", original.FirstName);
        }
    }
}
