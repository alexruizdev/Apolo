using Models;
using Moq;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class PayerFormViewModelTests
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
        public void CreateMode_RequiresFirstOrLastNameAndUpdatesLiveValidation()
        {
            var form = new PayerFormViewModel(_localizerMock.Object, _mockUserProfileService.Object);

            Assert.IsFalse(form.IsEditMode);
            Assert.AreEqual(ResourceKeys.Payers.NewTitle, form.DialogTitle);
            Assert.IsFalse(form.IsPrimaryButtonEnabled);
            Assert.IsTrue(form.OpenInfoBar);
            Assert.AreEqual(InfoBarType.Error, form.InfoBarType);

            form.Payer.FirstName = "Alice ";
            Assert.IsTrue(form.IsPrimaryButtonEnabled);
            Assert.IsFalse(form.OpenInfoBar);
            Assert.AreEqual("Alice ", form.Payer.FirstName);

            form.Payer.FirstName = "   ";
            Assert.IsFalse(form.IsPrimaryButtonEnabled);
            Assert.IsTrue(form.OpenInfoBar);

            form.Payer.LastName = "Smith";
            Assert.IsTrue(form.IsPrimaryButtonEnabled);
            Assert.IsFalse(form.OpenInfoBar);
        }

        [TestMethod]
        public void EditMode_CopiesValuesIntoWorkingCopyAndValidates()
        {
            var original = new PayerViewModel(new PayerSummary(
                Guid.NewGuid(),
                "John",
                "Doe",
                25m,
                "123 Main St",
                "28001",
                "Madrid",
                "12345678A"));

            var form = new PayerFormViewModel(original, _localizerMock.Object, _mockUserProfileService.Object);

            Assert.IsTrue(form.IsEditMode);
            Assert.AreEqual(ResourceKeys.Payers.EditTitle, form.DialogTitle);
            Assert.IsTrue(form.IsPrimaryButtonEnabled);
            Assert.IsFalse(form.OpenInfoBar);
            Assert.AreEqual(original.Id, form.Payer.Id);

            // Editing form copy does not mutate original until saved
            form.Payer.FirstName = "Jane";
            Assert.AreEqual("John", original.FirstName);
        }

        [TestMethod]
        public void PayerViewModel_TrimFieldsAndConversionsWork()
        {
            var vm = new PayerViewModel(new PayerSummary(
                Guid.NewGuid(),
                " John ",
                " Doe ",
                15m,
                " St ",
                " 123 ",
                " City ",
                " NIF "));

            vm.TrimFields();
            Assert.AreEqual("John", vm.FirstName);
            Assert.AreEqual("Doe", vm.LastName);
            Assert.AreEqual("John Doe", vm.Name);
            Assert.AreEqual("St", vm.Address);
            Assert.AreEqual("123", vm.Zip);
            Assert.AreEqual("City", vm.City);
            Assert.AreEqual("NIF", vm.TaxId);

            var entity = vm.ToEntity();
            Assert.AreEqual("John", entity.FirstName);
            Assert.AreEqual("123", entity.ZipCode);

            var summary = vm.ToSummary();
            Assert.AreEqual(vm.Id, summary.Id);
            Assert.AreEqual(15m, summary.Outstanding);
        }
    }
}
