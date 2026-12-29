using Models;

namespace Repository
{
    public interface IServiceRepository
    {
        Task<IEnumerable<ServiceSummary>> GetServicesAsync();
        Task AddAsync(Service entity);
        Task DeleteAsync(Guid id);
        Task UpdateAsync(Guid id, string name, bool isPricePerHour, decimal price);
    }

    public interface IPayerRepository
    {
        Task<PayerSummary> GetPayerSummaryNoOutstandingAsync(Guid payerId);
        Task<IEnumerable<PayerSummary>> GetPayersAsync();
        Task<IEnumerable<PayerOption>> GetPayerOptionsAsync();
        Task<IEnumerable<PayerOption>> GetPayerOptionsByUnbilledSessions();
        Task AddAsync(Payer payer);
        Task DeleteAsync(Guid id);
        Task UpdateAsync(Guid payerId, string firstName, string lastName, 
            string address, string zipCode, string city, string taxId);
    }

    public interface IClientRepository
    {
        Task<IEnumerable<ClientSummary>> GetSudentsAsync();
        Task AddAsync(Client client);
        Task DeleteAsync(Guid id);
        Task UpdateAsync(Guid clientId, Guid payerId, string firstName, string lastName);
        Task<IEnumerable<ClientOption>> GetClientOptionsAsync();
    }

    public interface ISpecificationRepository
    {
        Task AddSpecificationAsync(Specification specification);
        Task<IEnumerable<SpecificationSummary>> GetSpecificationsAsync();
        Task<IEnumerable<SpecificationOption>> GetSpecificationsForClientAsync(IEnumerable<Guid> clientsIds);
        Task DeleteAsync(Guid id);
        Task UpdateAsync(Specification s);
        Task IncrementUsageAsync(Guid id);
    }

    public interface ISessionRepository
    {
        Task<IEnumerable<SessionSummary>> GetSessionsAsync(string clientName,
            string payerName,
            bool? isPaid, 
            DateOnly? startDate,
            DateOnly? endDate);
        Task AddSessionsAsync(IEnumerable<Session> sessions);
        Task UpdateSession(Session l);
        Task UpdateSessionsPayment(IEnumerable<Guid> sessionsIds, bool isPaid);
        Task DeleteAsync(Guid id);
        Task UnassignBillToSessions(IEnumerable<Guid> sessionsIds);
    }

    public interface IBillingRepository
    {
        Task<IEnumerable<SessionLine>> GetUnbilledSessionsAsync(Guid payerId);
        Task<IEnumerable<SessionLine>> GetSessionsFromBillAsync(Guid billId);
        Task<BillingDocument> CreateBillAsync(Guid payerId, List<Guid> ids, DocumentType type, DateTime newDate, decimal tip = 0m, int? sequence = null, decimal irpfPercent = 0m, decimal ivaPercent = 0m);
        Task<int> GetNextSequenceNumberAsync(DocumentType type, int year);
        Task DeleteAsync(Guid id);
        Task<IEnumerable<BillingDocument>> GetBillSuggestionsAsync(string searchTerm);
        Task<BillingDocument> EditAsync(Guid id, DocumentType type, int sequence, DateTime newDate, decimal tip = 0m, decimal irpfPercent = 0m, decimal ivaPercent = 0m);
        Task<BillingDocument> UpdateBillAsync(
            Guid id,
            DocumentType type,
            int sequence,
            DateTime newDate,
            decimal tip,
            decimal irpfPercent,
            decimal ivaPercent,
            List<Guid> removedSessionIds,
            List<Guid> addedSessionIds,
            List<Guid> markPaidIds,
            List<Guid> markUnpaidIds);
        Task<BillingDocument> GetBill(Guid id);
        Task<IEnumerable<BillingDocument>> AdvancedSearchBillsAsync(Guid? payerId, bool? isPaid, DateTime? startDate, DateTime? endDate);
        Task<IEnumerable<BillSummary>> GetBillsAsync(string billName, string payerName, DocumentType? type, bool? isPaid, DateOnly? startDate, DateOnly? endDate);
        Task<BillSummary?> GetBillSummaryAsync(Guid id);
        Task AssignSessionsToBillAsync(Guid billId, List<Guid> sessionIds);
    }

    public interface IGeneralRepository
    {
        Task ClearDatabaseAsync();
        Task ClearArchiveAsync();
        Task ImportAllDataAsync(
            List<Service> services,
            List<Payer> payers,
            List<Client> clients,
            List<Specification> specifications,
            List<Session> sessions,
            List<BillingDocument> invoices);

        Task ImportArchiveAsync(
            List<Payer> payers,
            List<Client> clients,
            List<Session> sessions,
            List<BillingDocument> invoices);

        Task<(List<Service> Services, List<Payer> Payers, List<Client> Clients,
            List<Specification> Specifications, List<Session> Sessions, List<BillingDocument> Invoices)> GetAllDataAsync();
        Task<(List<Service> Services, List<Payer> Payers, List<Client> Clients,
            List<Specification> Specifications, List<Session> Sessions, List<BillingDocument> Invoices)> ExportArchiveAsync();
        Task<List<PayerActivityInfo>> GetPayersWithActivityAsync();
        Task ArchiveOldDataAsync(List<Guid> payerIds);
        Task<List<PayerOption>> GetPayersFromArchiveAsync();
        Task RetrieveDataFromArchiveAsync(List<Guid> payerIds);
    }

    public interface IDashboardRepository
    {
        Task<decimal> GetTotalUnpaidAmountAsync();
        Task<decimal> GetMonthlyEarningsAsync(int year, int month);
        Task<decimal> GetMonthlyTipsAsync(int year, int month);
        Task<int> GetMonthlySessionCountAsync(int year, int month);
        Task<int> GetLateCancellationCountThisMonthAsync(int year, int month);
        Task<decimal> GetMonthlyHoursWorkedAsync(int year, int month);
        Task<decimal> GetYearlyHoursWorkedAsync(int year);
        Task<List<decimal>> GetYearlyIncomeTrendAsync(int year);
        Task<Dictionary<string, decimal>> GetTopPayersThisMonthAsync(int year, int month, int limit = 5);
        Task<Dictionary<string, decimal>> GetRevenueByServiceThisMonthAsync(int year, int month);
        Task<(int Paid, int Unpaid)> GetPaidVsUnpaidCountThisMonthAsync(int year, int month);
    }
}
