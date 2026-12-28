using Models;
using Repository;

namespace Apolo.Tests.Data
{
    [TestClass]
    public class ClientRepositoryTests : RepositoryTests
    {
        private ClientRepository _repository = null!;

        [TestInitialize]
        public override void Setup()
        {
            base.Setup();
            _repository = new ClientRepository(_context);
        }

        // --- GetClientsAsync Tests ---

        [TestMethod]
        public async Task GetClientsAsync_IncludesPayerFullName()
        {
            // Act
            var results = (await _repository.GetSudentsAsync()).ToList();

            // Assert
            Assert.HasCount(11, results);
            Assert.AreEqual("Alice", results[0].FirstName);
            Assert.AreEqual("Doe", results[0].LastName);
            Assert.AreEqual(_data.Payers[0].Id, results[0].PayerId);
            Assert.AreEqual("John Doe", results[0].PayerName);
        }

        // --- AddAsync Tests ---

        [TestMethod]
        public async Task AddAsync_ShouldActuallyBeAdd_GivenCurrentImplementation()
        {

            var client = new Client { FirstName = "New", LastName = "Client", PayerId = _data.Payers[0].Id };

            await _repository.AddAsync(client);

            Assert.HasCount(12, _context.Clients);
        }

        [TestMethod]
        public async Task AddAsync_WithoutValidPayer_ThrowsInvalidOperationException()
        {
            var orphanClient = new Client { FirstName = "New", LastName = "Client", PayerId = Guid.NewGuid() };

            var ex = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await _repository.AddAsync(orphanClient);
            });

            StringAssert.Contains(ex.Message, "Payer with ID");
        }

        [TestMethod]
        public async Task AddAsync_ExistingClient_UpdatesExistingRecord()
        {

            var client = _data.Clients[0];
            client.PayerId = _data.Payers[1].Id; // Change Payer to test update behavior

            var ex = await Assert.ThrowsAsync<InvalidDataException>(async () =>
            {
                await _repository.AddAsync(client);
            });

            StringAssert.Contains(ex.Message, "This client already exists");

            var clientInDb = await _context.Clients.FindAsync(client.Id);

            Assert.HasCount(11, _context.Clients);
            Assert.IsNotNull(clientInDb);
        }

        // --- DeleteAsync Tests ---

        [TestMethod]
        public async Task DeleteAsync_NonExistentId_ThrowsArgumentNullException()
        {
            // Act & Assert
            var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            {
                await _repository.DeleteAsync(Guid.NewGuid());
            });

            // Verify the message contains the specific text we expect
            StringAssert.Contains(exception.Message, "Client not found");
        }

        [TestMethod]
        public async Task DeleteAsync()
        {
            var id = _data.Clients[10].Id;
            // Act
            await _repository.DeleteAsync(id);

            // Assert
            Assert.HasCount(10, _context.Clients);
        }

        // --- UpdateAsync Tests ---

        [TestMethod]
        public async Task UpdateAsync_ChangesPayerLink()
        {
            // Act: Move client to Payer Two
            await _repository.UpdateAsync(_data.Clients[0].Id, _data.Payers[1].Id, "Kid", "NewLastName");

            // Assert
            var updated = _context.Clients.Find(_data.Clients[0].Id);
            Assert.AreEqual(_data.Payers[1].Id, updated!.PayerId);
            Assert.AreEqual("NewLastName", updated.LastName);
        }

        [TestMethod]
        public async Task UpdateAsync_NonExistentId_ThrowsArgumentNullException()
        {
            // Act & Assert
            await Assert.ThrowsAsync<ArgumentNullException>(async () =>
            {
                await _repository.UpdateAsync(Guid.NewGuid(), Guid.NewGuid(), "John", "Doe");
            });
        }

        [TestMethod]
        public async Task UpdateAsync_InvalidPayerId_ThrowsDbUpdateException()
        {
            // Act & Assert
            // This usually throws a DbUpdateException because of the Foreign Key constraint
            await Assert.ThrowsAsync<Microsoft.EntityFrameworkCore.DbUpdateException>(async () =>
            {
                await _repository.UpdateAsync(_data.Clients[0].Id, Guid.NewGuid(), "Kid", "NewName");
            });
        }


        // --- GetClientOptionsAsync Tests ---

        [TestMethod]
        public async Task GetClientOptionsAsync_ReturnsAllClients_InAlphabeticalOrder()
        {
            var results = (await _repository.GetClientOptionsAsync()).ToList();

            Assert.HasCount(11, results);

            Assert.AreEqual("Alice Doe", results[0].FullName);
            Assert.AreEqual("Bob Doe", results[1].FullName);
            Assert.AreEqual("Charlie Smith", results[2].FullName);
        }

    }
}
