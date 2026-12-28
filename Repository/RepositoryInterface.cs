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
        Task<IEnumerable<PayerOption>> GetPayerOptionsByUnbilledLessons();
        Task AddAsync(Payer payer);
        Task DeleteAsync(Guid id);
        Task UpdateAsync(Guid payerId, string firstName, string lastName, 
            string address, string zipCode, string city, string taxId);
    }

    public interface IStudentRepository
    {
        Task<IEnumerable<StudentSummary>> GetSudentsAsync();
        Task AddAsync(Student student);
        Task DeleteAsync(Guid id);
        Task UpdateAsync(Guid studentId, Guid payerId, string firstName, string lastName);
        Task<IEnumerable<StudentOption>> GetStudentOptionsAsync();
    }

    public interface ISpecificationRepository
    {
        Task AddSpecificationAsync(Specification specification);
        Task<IEnumerable<SpecificationSummary>> GetSpecificationsAsync();
        Task<IEnumerable<SpecificationOption>> GetSpecificationsForStudentAsync(IEnumerable<Guid> studentsIds);
        Task DeleteAsync(Guid id);
        Task UpdateAsync(Specification s);
        Task IncrementUsageAsync(Guid id);
    }

    public interface ILessonRepository
    {
        Task<IEnumerable<LessonSummary>> GetLessonsAsync(string studentName,
            string payerName,
            bool? isPaid, 
            DateOnly? startDate,
            DateOnly? endDate);
        Task AddLessonAsync(Lesson l);
        Task UpdateLesson(Lesson l);
        Task UpdateLessonsPayment(IEnumerable<Guid> lessonsIds, bool isPaid);
        Task DeleteAsync(Guid id);
        Task UnassignBillToLessons(IEnumerable<Guid> lessonsIds);
    }

    public interface IBillingRepository
    {
        Task<IEnumerable<LessonLine>> GetUnbilledLessonsAsync(Guid payerId);
        Task<IEnumerable<LessonLine>> GetLessonsFromBillAsync(Guid billId);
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
            List<Guid> removedLessonIds,
            List<Guid> addedLessonIds,
            List<Guid> markPaidIds,
            List<Guid> markUnpaidIds);
        Task<BillingDocument> GetBill(Guid id);
        Task<IEnumerable<BillingDocument>> AdvancedSearchBillsAsync(Guid? payerId, bool? isPaid, DateTime? startDate, DateTime? endDate);
        Task<IEnumerable<BillSummary>> GetBillsAsync(string billName, string payerName, DocumentType? type, bool? isPaid, DateOnly? startDate, DateOnly? endDate);
        Task<BillSummary?> GetBillSummaryAsync(Guid id);
        Task AssignLessonsToBillAsync(Guid billId, List<Guid> lessonIds);
    }

    public interface IGeneralRepository
    {
        Task ClearDatabaseAsync();
        Task ClearArchiveAsync();
        Task ImportAllDataAsync(
            List<Service> services,
            List<Payer> payers,
            List<Student> students,
            List<Specification> specifications,
            List<Lesson> lessons,
            List<BillingDocument> invoices);

        Task ImportArchiveAsync(
            List<Payer> payers,
            List<Student> students,
            List<Lesson> lessons,
            List<BillingDocument> invoices);

        Task<(List<Service> Services, List<Payer> Payers, List<Student> Students,
            List<Specification> Specifications, List<Lesson> Lessons, List<BillingDocument> Invoices)> GetAllDataAsync();
        Task<(List<Service> Services, List<Payer> Payers, List<Student> Students,
            List<Specification> Specifications, List<Lesson> Lessons, List<BillingDocument> Invoices)> ExportArchiveAsync();
        Task<List<PayerActivityInfo>> GetPayersWithActivityAsync();
        Task ArchiveOldDataAsync(List<Guid> payerIds);
        Task<List<PayerOption>> GetPayersFromArchiveAsync();
        Task RetrieveDataFromArchiveAsync(List<Guid> payerIds);
    }

    public interface IDashboardRepository
    {
        Task<decimal> GetTotalUnpaidAmountAsync();
        Task<decimal> GetMonthlyEarningsAsync(int year, int month);
        Task<int> GetMonthlyLessonCountAsync(int year, int month);
        Task<List<decimal>> GetYearlyIncomeTrendAsync(int year);
        Task<Dictionary<string, decimal>> GetTopPayersThisMonthAsync(int year, int month, int limit = 5);
        Task<(int Paid, int Unpaid)> GetPaidVsUnpaidCountThisMonthAsync(int year, int month);
    }
}
