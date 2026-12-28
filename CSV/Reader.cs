using CsvHelper;
using CsvHelper.Configuration;
using Models;

namespace CSV
{
    public interface IReader
    {
        public List<Service> Services { get; } 
        public List<Payer> Payers { get; } 
        public List<Student> Students { get; } 
        public List<Specification> Specifications { get; } 
        public List<Session> Sessions { get; } 
        public List<BillingDocument> Bills { get; }
        Task ReadCSV(string filePath, bool isArchive); 
    }

    public class Reader : IReader
    {
        public List<Service> Services { get; } = [];
        public List<Payer> Payers { get; } = [];
        public List<Student> Students { get; } = [];
        public List<Specification> Specifications { get; } = [];
        public List<Session> Sessions { get; } = [];
        public List<BillingDocument> Bills { get; } = [];

        readonly private CsvConfiguration Config = new(System.Globalization.CultureInfo.InvariantCulture)
        {
            MissingFieldFound = null,
            HeaderValidated = null
        };

        public Task ReadCSV(string filePath, bool isArchive)
        {
            return Task.Run(() =>
            {
                try
                {
                    ReadServices(filePath);
                    ReadPayers(filePath);
                    ReadStudents(filePath);
                    if (!isArchive)
                        ReadSpecification(filePath);
                    ReadBills(filePath);
                    ReadSessions(filePath);
                }
                catch (Exception ex)
                {
                    throw new Exception($"Error reading CSV files: {ex.Message}");
                }
            });
        }

        private static string GenerateFullPath(string folder, string filename)
        {
            var path = Path.Combine(folder, $"{filename}.csv");
            if (!File.Exists(path))
                throw new ArgumentException($"Missing '{filename}.csv' in the folder '{folder}'.");
            return path;
        }

        private void ReadServices(string folder)
        {
            var path = GenerateFullPath(folder, "Services");

            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, Config);
            csv.Context.RegisterClassMap<ServiceMap>();

            Services.AddRange([.. csv.GetRecords<Service>()]);
        }

        private void ReadPayers(string folder)
        {
            var path = GenerateFullPath(folder, "Payers");

            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, Config);
            csv.Context.RegisterClassMap<PayerMap>();

            Payers.AddRange([.. csv.GetRecords<Payer>()]);
        }

        private void ReadStudents(string folder)
        {
            var path = GenerateFullPath(folder, "Students");

            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, Config);
            csv.Context.RegisterClassMap<StudentMap>();

            Students.AddRange([.. csv.GetRecords<Student>()]);
        }

        private void ReadSpecification(string folder)
        {
            var path = GenerateFullPath(folder, "Specifications");

            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, Config);
            csv.Context.RegisterClassMap<SpecificationMap>();

            Specifications.AddRange([.. csv.GetRecords<Specification>()]);
        }

        private void ReadSessions(string folder)
        {
            var path = GenerateFullPath(folder, "Sessions");

            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, Config);
            csv.Context.RegisterClassMap<SessionMap>();
            var sessionsList = csv.GetRecords<SessionData>().ToList();

            Sessions.AddRange([.. sessionsList.Select(l =>
            {
                // Backward compatibility: If an older CSV explicitly specifies IsPricePerHour == false,
                // the session was flat-rate, so DurationMinutes should be null.
                int? duration = (l.IsPricePerHour.HasValue && !l.IsPricePerHour.Value)
                    ? null
                    : l.DurationMinutes;

                return new Session(l.Date, l.Name, l.IsPaid, l.StudentId, l.BillingDocumentId,
                    duration, l.BasePrice, l.IsOnline, l.TravelAllowance, l.IsWeekendOrHoliday,
                    l.WeekendFee, l.PriceRounding, l.Notes, l.IsLateCancellation)
                {
                    Id = l.Id
                };
            })]);

            // Convert older session tips to their corresponding billing document if document tip is not already set
            foreach (var group in sessionsList.Where(l => l.BillingDocumentId.HasValue && l.Tip.HasValue && l.Tip.Value > 0)
                                             .GroupBy(l => l.BillingDocumentId!.Value))
            {
                var bill = Bills.FirstOrDefault(b => b.Id == group.Key);
                if (bill != null && bill.Tip == 0)
                {
                    bill.Tip = group.Sum(l => l.Tip!.Value);
                }
            }
        }

        private void ReadBills(string folder)
        {
            var path = GenerateFullPath(folder, "Bills");

            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, Config);
            csv.Context.RegisterClassMap<BillMap>();
            var bills = csv.GetRecords<BillData>();

            Bills.AddRange([.. bills.Select(b => new BillingDocument(b.CreatedUTC) 
            { 
                Id = b.Id, 
                Type = b.Type,
                PayerId = b.PayerId,
                SequenceNumber = b.SequenceNumber,
                Tip = b.Tip,
                IrpfPercent = b.IrpfPercent,
                IvaPercent = b.IvaPercent
            })]);
        }
    }
}
