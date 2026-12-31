using Models;
using Moq;
using ViewModels;

namespace Apolo.Tests.ViewModels
{
    [TestClass]
    public class ServiceFormViewModelTests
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
        public void CreateMode_ValidatesNameAndNonNegativePriceLive()
        {
            var form = new ServiceFormViewModel(_localizerMock.Object, _mockUserProfileService.Object);

            Assert.IsFalse(form.IsEditMode);
            Assert.AreEqual(ResourceKeys.Services.NewTitle, form.DialogTitle);
            Assert.IsTrue(form.Service.IsPricePerHour);
            Assert.IsFalse(form.IsPrimaryButtonEnabled);
            Assert.IsFalse(form.OpenInfoBar);

            form.Service.Name = "Guitar Session";
            Assert.IsTrue(form.IsPrimaryButtonEnabled);
            Assert.IsFalse(form.OpenInfoBar);

            form.Service.Price = -10m;
            Assert.IsFalse(form.IsPrimaryButtonEnabled);
            Assert.IsTrue(form.OpenInfoBar);

            form.Service.Price = 35m;
            Assert.IsTrue(form.IsPrimaryButtonEnabled);
            Assert.IsFalse(form.OpenInfoBar);
        }

        [TestMethod]
        public void EditMode_CopiesValuesAndValidates()
        {
            var original = new ServiceViewModel(new ServiceSummary(
                Guid.NewGuid(),
                "Math Tutoring",
                false,
                40m));

            var form = new ServiceFormViewModel(original, _localizerMock.Object, _mockUserProfileService.Object);

            Assert.IsTrue(form.IsEditMode);
            Assert.AreEqual(ResourceKeys.Services.EditTitle, form.DialogTitle);
            Assert.IsTrue(form.IsPrimaryButtonEnabled);
            Assert.AreEqual(original.Id, form.Service.Id);
            Assert.IsFalse(form.Service.IsPricePerHour);

            form.Service.Name = "Updated Math";
            Assert.AreEqual("Math Tutoring", original.Name);
        }
    }
}
