using Models;

namespace Apolo.Tests.Models
{
    [TestClass]
    public class ModelsTests
    {
        [TestMethod]
        public void TestPayerSummaryFullName()
        {
            var payer = new PayerSummary(new System.Guid(), "First", "Name", 0, null, null, null, null);
            Assert.AreEqual("First Name", payer.Name);
        }

        [TestMethod]
        public void TestPayerFullName()
        {
            var payer = new Payer()
            {
                FirstName = "First",
                LastName = "Name"
            };
            Assert.AreEqual("First Name", payer.FullName);
            Assert.AreEqual("First Name", payer.ToString());
            Assert.IsNull(payer.Address);
            Assert.IsNull(payer.ZipCode);
            Assert.IsNull(payer.City);
            Assert.IsNull(payer.TaxId);
            Assert.IsEmpty(payer.Students);
        }

        [TestMethod]
        public void TestStudentSummaryFullName()
        {
            var student = new StudentSummary(new System.Guid(), "First", "Name", new System.Guid(), "Payer Name");
            Assert.AreEqual("First Name", student.Name);
        }

        [TestMethod]
        public void TestStudentFullName()
        {
            var student = new Student()
            {
                FirstName = "First",
                LastName = "Name",
                PayerId = new System.Guid()
            };
            Assert.AreEqual("First Name", student.FullName);
            Assert.IsEmpty(student.Sessions);
            Assert.IsEmpty(student.Specifications);
        }

        [TestMethod]
        public void TestSessionSummary()
        {
            var longNote = "This is a long note, more than 70 characters, enough to test the functionality.";
            var shortNote = "This is a long note, more than 70 characters, enough to test the funct...";
            var session = new SessionSummary(Id: Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Today), "Session",
                FinalPrice: 65, IsPaid: true, StudentId: Guid.NewGuid(), "Student", BillingDocumentId: Guid.NewGuid(),
                "09-2025-0001", false, DurationMinutes: 60, BasePrice: 30, IsOnline: false, TravelAllowance: 5,
                IsWeekendOrHoliday: false, WeekendFee: 5, PriceRounding: 0.5m, longNote);

            Assert.AreEqual(shortNote, session.ShortNote);
        }

        [TestMethod]
        public void TestSession()
        {
            var date = new DateOnly(2025, 11, 12);
            var studentId = Guid.NewGuid();
            var billingDocumentId = Guid.NewGuid();

            var shortNote = "This is a short note.";
            var session = new Session(date, "Session", isPaid: false, studentId, null,
                durationMinutes: null, basePrice: 90, isOnline: true, travelAllowance: 5, isWeekendOrHoliday: true, weekendFee: 5, priceRounding: 0.5m,
                shortNote);
            Assert.AreEqual(95, session.FinalPrice);

            Assert.IsTrue(session.Set(duration: null, price: 35, online: false,
                travel: 5, weekend: false, fee: 5, priceRounding: 0.5m));
            Assert.AreEqual(40m, session.FinalPrice);

            Assert.IsEmpty(Session.Truncate(null, 10));
            Assert.AreEqual(shortNote, Session.Truncate(shortNote, 70));

            Assert.IsTrue(session.Set(duration: 64, price: 35, online: false, travel: 7.5m,
                weekend: false, fee: 7.5m, priceRounding: 0.5m));
            Assert.IsNotNull(session.DurationMinutes);
            Assert.AreEqual(64, session.DurationMinutes.Value);
            Assert.AreEqual(35, session.BasePrice);
            Assert.IsFalse(session.IsOnline);
            Assert.AreEqual(7.5m, session.TravelAllowance);
            Assert.IsFalse(session.IsWeekendOrHoliday);
            Assert.AreEqual(7.5m, session.WeekendFee);
            Assert.AreEqual(45m, session.FinalPrice);

            session.IsPaid = true;
            Assert.IsFalse(session.Set(duration: 90, price: 35, online: false, travel: 7.5m,
                weekend: false, fee: 7.5m, priceRounding: 0.5m));
            Assert.IsNotNull(session.DurationMinutes);
            Assert.AreEqual(64, session.DurationMinutes.Value);

            session.IsPaid = false;
            session.BillingDocumentId = billingDocumentId;
            Assert.IsFalse(session.Set(duration: 90, price: 35, online: false, travel: 7.5m,
                weekend: false, fee: 7.5m, priceRounding: 0.5m));
            Assert.IsNotNull(session.DurationMinutes);
            Assert.AreEqual(64, session.DurationMinutes.Value);
        }

        [TestMethod]
        public void TestUserProfile()
        {
            var profile = new UserProfile();
            Assert.IsEmpty(profile.FullName);
            Assert.IsEmpty(profile.Address);
            Assert.IsEmpty(profile.ZipCode);
            Assert.IsEmpty(profile.City);
            Assert.IsEmpty(profile.Phone);
            Assert.IsEmpty(profile.TaxId);
            Assert.IsEmpty(profile.Email);
            Assert.IsEmpty(profile.BankName);
            Assert.IsEmpty(profile.BankAccount);
            Assert.AreEqual(0, profile.IvaPercent);
            Assert.AreEqual(0, profile.IrpfPercent);
            Assert.AreEqual(0, profile.TravelAllowance);
            Assert.AreEqual(0, profile.WeekendFee);
            Assert.AreEqual(CurrencyHelper.DefaultCurrencyCode, profile.Currency);
        }

        [TestMethod]
        public void TestFullName()
        {
            var fullName = Helper.GetFullName("First", "Last");
            Assert.AreEqual("First Last", fullName);
            fullName = Helper.GetFullName("First", "");
            Assert.AreEqual("First", fullName);
            fullName = Helper.GetFullName("", "Last");
            Assert.AreEqual("Last", fullName);
            fullName = Helper.GetFullName("", "");
            Assert.AreEqual("", fullName);
        }

        [TestMethod]
        public void TestConvertToServiceSummary()
        {
            var service = new Service()
            {
                Id = Guid.NewGuid(),
                Name = "Service 1",
                IsPricePerHour = true,
                Price = 30
            };
            var summary = Helper.ConvertToServiceSummary(service);
            Assert.AreEqual(service.Id, summary.Id);
            Assert.AreEqual(service.Name, summary.Name);
            Assert.AreEqual(service.IsPricePerHour, summary.IsPricePerHour);
            Assert.AreEqual(service.Price, summary.Price);
        }

        [TestMethod]
        public void TestDummyData()
        {
            var data = new DummyData();

            // Services
            {
                Assert.HasCount(6, data.Services);
                Assert.AreEqual(1, data.Services.Count(s => !s.IsPricePerHour));
            }

            // Payers
            {
                Assert.HasCount(10, data.Payers);

                var payerActivities = data.PayerActivities();
                Assert.AreEqual("John Doe", payerActivities[0].PayerName);
                Assert.IsNotNull(payerActivities[0].LastSessionDate);
                Assert.AreEqual("John Doe - Last activity: 18/08/2025", payerActivities[0].Display);
                Assert.AreEqual("Isabel Fernandez", payerActivities[8].PayerName);
                Assert.IsNull(payerActivities[8].LastSessionDate);
                Assert.AreEqual("Isabel Fernandez - No recorded activity", payerActivities[8].Display);

                var payerOptions = data.PayerOptionsByUnbilledSessions();
                Assert.HasCount(10, payerOptions);
                Assert.AreEqual("Carlos Gomez - 1 session", payerOptions[2].FullName);
                Assert.AreEqual("Olivia Dubois - 4 sessions", payerOptions[7].FullName);

                var payerSummaries = data.PayerSummaries();
                Assert.AreEqual(0, payerSummaries[0].Outstanding);
                Assert.AreEqual(0, payerSummaries[1].Outstanding);
                Assert.AreEqual(90, payerSummaries[2].Outstanding);
                Assert.AreEqual(35, payerSummaries[3].Outstanding);
                Assert.AreEqual(65, payerSummaries[4].Outstanding);
                Assert.AreEqual(110, payerSummaries[5].Outstanding);
                Assert.AreEqual(35, payerSummaries[6].Outstanding);
                Assert.AreEqual(260, payerSummaries[7].Outstanding);
                Assert.AreEqual(0, payerSummaries[8].Outstanding);
                Assert.AreEqual(0, payerSummaries[9].Outstanding);

                Assert.HasCount(5, data.ArchivePayers);
            }

            // Students
            {
                Assert.HasCount(11, data.Students);
                var studentOption = data.StudentOptions.First();
                var studentSummary = data.StudentSummaries.Last();
                Assert.AreEqual("Alice Doe", studentOption.FullName);
                Assert.AreEqual("Lucia", studentSummary.FirstName);
                Assert.AreEqual("Garcia", studentSummary.LastName);
                Assert.AreEqual("David Garcia", studentSummary.PayerName);

                Assert.HasCount(8, data.ArchiveStudents);
                var archiveStudentOption = data.ArchiveStudentOptions.First();
                var archiveStudentSummary = data.ArchiveStudentSummaries.Last();
                Assert.AreEqual("Ethan Clark", archiveStudentOption.FullName);
                Assert.AreEqual("Layla", archiveStudentSummary.FirstName);
                Assert.AreEqual("Al-Farsi", archiveStudentSummary.LastName);
                Assert.AreEqual("Fatima Al-Farsi", archiveStudentSummary.PayerName);
            }

            // Specifications
            {
                Assert.HasCount(10, data.SpecificationOptions);
                var spec = data.SpecificationOptions.First();
                Assert.AreEqual("Math Tutoring - Alice", spec.Display);
                Assert.IsNull(spec.Price);
                Assert.AreEqual(60, spec.DurationMinutes);
                Assert.IsTrue(spec.IsOnline);
                Assert.IsFalse(spec.IsWeekend);

                var specSummary = data.SpecificationSummaries[1];
                Assert.AreEqual("Science Tutoring - Bob", specSummary.Name);
                Assert.AreEqual("Bob Doe", specSummary.StudentName);
                Assert.AreEqual("Science Tutoring", specSummary.ServiceName);
                Assert.AreEqual(90, specSummary.DurationMinutes);
                Assert.IsNotNull(specSummary.Price);
                Assert.AreEqual(75, specSummary.Price.Value);
                Assert.IsFalse(specSummary.IsOnline);
                Assert.IsTrue(specSummary.IsWeekendOrHoliday);
                Assert.AreEqual(3, specSummary.UsageCount);
            }

            // Bills
            {
                Assert.HasCount(24, data.Bills);
                var bill = data.BillSummaries.First();
                Assert.AreEqual(DocumentType.Invoice, bill.Type);
                Assert.AreEqual("06-2024-4", bill.Name);
                Assert.AreEqual("30/06/2024", bill.Date);

                Assert.HasCount(10, data.ArchiveBills);
                var archiveBill = data.ArchiveBillSummaries[1];
                Assert.AreEqual(DocumentType.Ticket, archiveBill.Type);
                Assert.AreEqual("TCK-12-2025-8", archiveBill.Name);
                Assert.AreEqual("15/12/2025", archiveBill.Date);
            }

            // Sessions
            {
                Assert.HasCount(44, data.Sessions);

                Assert.AreEqual(40, data.Sessions[0].FinalPrice);
                Assert.AreEqual(72.5m, data.Sessions[1].FinalPrice);
                Assert.AreEqual(42, data.Sessions[2].FinalPrice);
                Assert.AreEqual(72.5m, data.Sessions[3].FinalPrice);
                Assert.AreEqual(60, data.Sessions[4].FinalPrice);
                Assert.AreEqual(52.5m, data.Sessions[5].FinalPrice);
                Assert.AreEqual(42, data.Sessions[6].FinalPrice);
                Assert.AreEqual(75, data.Sessions[7].FinalPrice);
                Assert.AreEqual(35, data.Sessions[8].FinalPrice);
                Assert.AreEqual(95, data.Sessions[9].FinalPrice);
                Assert.AreEqual(35, data.Sessions[10].FinalPrice);
                Assert.AreEqual(101, data.Sessions[11].FinalPrice);
                Assert.AreEqual(35, data.Sessions[12].FinalPrice);
                Assert.AreEqual(107.5m, data.Sessions[13].FinalPrice);
                Assert.AreEqual(35, data.Sessions[14].FinalPrice);
                Assert.AreEqual(107.5m, data.Sessions[15].FinalPrice);
                Assert.AreEqual(90, data.Sessions[16].FinalPrice);
                Assert.AreEqual(90, data.Sessions[17].FinalPrice);
                Assert.AreEqual(90, data.Sessions[18].FinalPrice);
                Assert.AreEqual(90, data.Sessions[19].FinalPrice);
                Assert.AreEqual(35, data.Sessions[20].FinalPrice);
                Assert.AreEqual(35, data.Sessions[21].FinalPrice);
                Assert.AreEqual(35, data.Sessions[22].FinalPrice);
                Assert.AreEqual(35, data.Sessions[23].FinalPrice);
                Assert.AreEqual(55, data.Sessions[24].FinalPrice);
                Assert.AreEqual(57.5m, data.Sessions[25].FinalPrice);
                Assert.AreEqual(57.5m, data.Sessions[26].FinalPrice);
                Assert.AreEqual(65, data.Sessions[27].FinalPrice);
                Assert.AreEqual(100, data.Sessions[28].FinalPrice);
                Assert.AreEqual(110, data.Sessions[29].FinalPrice);
                Assert.AreEqual(110, data.Sessions[30].FinalPrice);
                Assert.AreEqual(110, data.Sessions[31].FinalPrice);
                Assert.AreEqual(35, data.Sessions[32].FinalPrice);
                Assert.AreEqual(35, data.Sessions[33].FinalPrice);
                Assert.AreEqual(35, data.Sessions[34].FinalPrice);
                Assert.AreEqual(35, data.Sessions[35].FinalPrice);
                Assert.AreEqual(40, data.Sessions[36].FinalPrice);
                Assert.AreEqual(42.5m, data.Sessions[37].FinalPrice);
                Assert.AreEqual(42.5m, data.Sessions[38].FinalPrice);
                Assert.AreEqual(50, data.Sessions[39].FinalPrice);
                Assert.AreEqual(52.5m, data.Sessions[40].FinalPrice);
                Assert.AreEqual(52.5m, data.Sessions[41].FinalPrice);
                Assert.AreEqual(52.5m, data.Sessions[42].FinalPrice);
                Assert.AreEqual(52.5m, data.Sessions[43].FinalPrice);

                var sessionsByPayer = data.SessionLinesByPayer(data.Payers[0].Id);
                Assert.HasCount(8, sessionsByPayer);
                Assert.AreEqual(new DateOnly(2024, 06, 10), sessionsByPayer[0].Date);
                Assert.AreEqual("Math Tutoring - Alice", sessionsByPayer[0].Name);
                Assert.AreEqual("Alice Doe", sessionsByPayer[0].StudentName);
                Assert.AreEqual(40, sessionsByPayer[0].FinalPrice);
                Assert.IsTrue(sessionsByPayer[0].IsPaid);

                var sessionsByBill = data.SessionsLinesByBill(data.Bills[2].Id);
                Assert.HasCount(4, sessionsByBill);
                Assert.AreEqual(new DateOnly(2025, 03, 05), sessionsByBill[0].Date);
                Assert.AreEqual("Math Tutoring - Alice", sessionsByBill[0].Name);
                Assert.AreEqual("Alice Doe", sessionsByBill[0].StudentName);
                Assert.AreEqual(60, sessionsByBill[0].FinalPrice);
                Assert.IsTrue(sessionsByBill[0].IsPaid);

                Assert.HasCount(23, data.ArchiveSessions);
            }
        }
        [TestMethod]
        public void GenerateReport()
        {
            // online, weekend, price per hour, 2 weekly
            ProposalInput input = new()
            {
                ServiceName = "Test",
                BasePrice = 30,
                IsOnline = true,
                TravelAllowance = 10,
                IsWeekendOrHoliday = true,
                WeekendFee = 5,
                IsPricePerHour = true,
                Duration = 90,
                Frequency = 2,
                Unit = FrequencyUnit.PerWeek
            };

            ProposalReport report = ProposalService.CalculateProposal(input);
            Assert.AreEqual("Test", report.ServiceName);
            Assert.AreEqual(35, report.BasePrice);
            Assert.AreEqual("1.5", report.RateMultiplier);
            Assert.AreEqual(52.5m, report.Subtotal);
            Assert.AreEqual(90, report.Duration);
            Assert.AreEqual(5, report.WeekendFeeApplied);
            Assert.AreEqual(0, report.TravelAllowanceApplied);

            Assert.AreEqual(52.5m, report.PricePerSession);
            Assert.AreEqual(8.66, report.SessionsPerMonth);
            Assert.AreEqual(454.65m, report.PricePerMonth);

            Assert.IsNotNull(report.AlternativeFee);
            Assert.AreEqual("WEEK DAY OPTION", report.AlternativeFee.Label);
            Assert.AreEqual(2, report.AlternativeFee.Frequency);
            Assert.AreEqual(FrequencyUnit.PerWeek, report.AlternativeFee.Unit);
            Assert.AreEqual(8.66, report.AlternativeFee.SessionsPerMonth);
            Assert.AreEqual(389.7m, report.AlternativeFee.TotalPricePerMonth);

            Assert.IsNotNull(report.AlternativeTravel);
            Assert.AreEqual("IN-PERSON OPTION", report.AlternativeTravel.Label);
            Assert.AreEqual(2, report.AlternativeTravel.Frequency);
            Assert.AreEqual(FrequencyUnit.PerWeek, report.AlternativeTravel.Unit);
            Assert.AreEqual(8.66, report.AlternativeTravel.SessionsPerMonth);
            Assert.AreEqual(541.25m, report.AlternativeTravel.TotalPricePerMonth);

            Assert.IsNotNull(report.BudgetRequested);
            Assert.AreEqual("REQUEST BUDGET", report.BudgetRequested.Label);
            Assert.AreEqual(2, report.BudgetRequested.Frequency);
            Assert.AreEqual(FrequencyUnit.PerWeek, report.BudgetRequested.Unit);
            Assert.AreEqual(8.66, report.BudgetRequested.SessionsPerMonth);
            Assert.AreEqual(454.65m, report.BudgetRequested.TotalPricePerMonth);

            Assert.IsNotNull(report.BudgetMinus);
            Assert.AreEqual("REDUCED OPTIONS (-1)", report.BudgetMinus.Label);
            Assert.AreEqual(1, report.BudgetMinus.Frequency);
            Assert.AreEqual(FrequencyUnit.PerWeek, report.BudgetMinus.Unit);
            Assert.AreEqual(4.33, report.BudgetMinus.SessionsPerMonth);
            Assert.AreEqual(227.325m, report.BudgetMinus.TotalPricePerMonth);

            Assert.IsNotNull(report.BudgetPlus);
            Assert.AreEqual("EXPANDED OPTIONS (+1)", report.BudgetPlus.Label);
            Assert.AreEqual(3, report.BudgetPlus.Frequency);
            Assert.AreEqual(FrequencyUnit.PerWeek, report.BudgetPlus.Unit);
            Assert.AreEqual(12.99, report.BudgetPlus.SessionsPerMonth);
            Assert.AreEqual(681.975m, report.BudgetPlus.TotalPricePerMonth);

            // in person, weekday, flat rate, 1 monthly
            input.IsOnline = false;
            input.IsWeekendOrHoliday = false;
            input.IsPricePerHour = false;
            input.Unit = FrequencyUnit.PerMonth;
            input.Frequency = 1;

            report = ProposalService.CalculateProposal(input);
            Assert.AreEqual("Test", report.ServiceName);
            Assert.AreEqual(30, report.BasePrice);
            Assert.AreEqual("1", report.RateMultiplier);
            Assert.AreEqual(30, report.Subtotal);
            Assert.AreEqual(90, report.Duration);
            Assert.AreEqual(0, report.WeekendFeeApplied);
            Assert.AreEqual(10, report.TravelAllowanceApplied);

            Assert.AreEqual(40m, report.PricePerSession);
            Assert.AreEqual(1, report.SessionsPerMonth);
            Assert.AreEqual(40, report.PricePerMonth);

            Assert.IsNotNull(report.AlternativeFee);
            Assert.AreEqual("WEEKEND OR HOLIDAY OPTION", report.AlternativeFee.Label);
            Assert.AreEqual(1, report.AlternativeFee.Frequency);
            Assert.AreEqual(FrequencyUnit.PerMonth, report.AlternativeFee.Unit);
            Assert.AreEqual(1, report.AlternativeFee.SessionsPerMonth);
            Assert.AreEqual(45m, report.AlternativeFee.TotalPricePerMonth);

            Assert.IsNotNull(report.AlternativeTravel);
            Assert.AreEqual("ONLINE OPTION", report.AlternativeTravel.Label);
            Assert.AreEqual(1, report.AlternativeTravel.Frequency);
            Assert.AreEqual(FrequencyUnit.PerMonth, report.AlternativeTravel.Unit);
            Assert.AreEqual(1, report.AlternativeTravel.SessionsPerMonth);
            Assert.AreEqual(30m, report.AlternativeTravel.TotalPricePerMonth);

            Assert.IsNotNull(report.BudgetRequested);
            Assert.AreEqual("REQUEST BUDGET", report.BudgetRequested.Label);
            Assert.AreEqual(1, report.BudgetRequested.Frequency);
            Assert.AreEqual(FrequencyUnit.PerMonth, report.BudgetRequested.Unit);
            Assert.AreEqual(1, report.BudgetRequested.SessionsPerMonth);
            Assert.AreEqual(40, report.BudgetRequested.TotalPricePerMonth);

            Assert.IsNotNull(report.BudgetMinus);
            Assert.AreEqual("REDUCED OPTIONS (-1)", report.BudgetMinus.Label);
            Assert.AreEqual(1, report.BudgetMinus.Frequency);
            Assert.AreEqual(FrequencyUnit.PerMonth, report.BudgetMinus.Unit);
            Assert.AreEqual(1, report.BudgetMinus.SessionsPerMonth);
            Assert.AreEqual(40, report.BudgetMinus.TotalPricePerMonth);

            Assert.IsNotNull(report.BudgetPlus);
            Assert.AreEqual("EXPANDED OPTIONS (+1)", report.BudgetPlus.Label);
            Assert.AreEqual(2, report.BudgetPlus.Frequency);
            Assert.AreEqual(FrequencyUnit.PerMonth, report.BudgetPlus.Unit);
            Assert.AreEqual(2, report.BudgetPlus.SessionsPerMonth);
            Assert.AreEqual(80, report.BudgetPlus.TotalPricePerMonth);
        }

        [TestMethod]
        public void TestRoundPrice()
        {
            // Default 0.50 step (factor 2)
            Assert.AreEqual(10.00m, Session.RoundPrice(10.20m, 0.50m));
            Assert.AreEqual(10.50m, Session.RoundPrice(10.25m, 0.50m));
            Assert.AreEqual(10.50m, Session.RoundPrice(10.74m, 0.50m));
            Assert.AreEqual(11.00m, Session.RoundPrice(10.75m, 0.50m));

            // 1.00 step (factor 1)
            Assert.AreEqual(10.00m, Session.RoundPrice(10.49m, 1.00m));
            Assert.AreEqual(11.00m, Session.RoundPrice(10.50m, 1.00m));

            // 0.25 step (factor 4)
            Assert.AreEqual(10.00m, Session.RoundPrice(10.12m, 0.25m));
            Assert.AreEqual(10.25m, Session.RoundPrice(10.13m, 0.25m));
            Assert.AreEqual(10.50m, Session.RoundPrice(10.38m, 0.25m));

            // 0.10 step (factor 10)
            Assert.AreEqual(10.10m, Session.RoundPrice(10.14m, 0.10m));
            Assert.AreEqual(10.20m, Session.RoundPrice(10.15m, 0.10m));

            // 0.05 step (factor 20)
            Assert.AreEqual(10.10m, Session.RoundPrice(10.12m, 0.05m));
            Assert.AreEqual(10.15m, Session.RoundPrice(10.13m, 0.05m));

            // Disabled (0m or negative) - standard 2 decimal places with AwayFromZero
            Assert.AreEqual(10.13m, Session.RoundPrice(10.125m, 0m));
            Assert.AreEqual(10.12m, Session.RoundPrice(10.124m, 0m));
            Assert.AreEqual(10.13m, Session.RoundPrice(10.125m, -1m));
        }

        [TestMethod]
        public void TestSessionGetPriceWithRounding()
        {
            // Price = 35/hr, 90 min (1.5h) => raw = 52.50
            // With 1.00 rounding => 53.00
            var priceRound1 = Session.GetPrice(isOnline: true, travelAllowance: 0, isWeekend: false, weekendFee: 0,
                basePrice: 35.00m, duration: 90, priceRounding: 1.00m);
            Assert.AreEqual(53.00m, priceRound1);

            // With 0.50 rounding => 52.50
            var priceRoundHalf = Session.GetPrice(isOnline: true, travelAllowance: 0, isWeekend: false, weekendFee: 0,
                basePrice: 35.00m, duration: 90, priceRounding: 0.50m);
            Assert.AreEqual(52.50m, priceRoundHalf);

            // Price = 33/hr, 70 min => raw = 38.50
            // With 5.00 rounding => 40.00
            var priceRound5 = Session.GetPrice(isOnline: true, travelAllowance: 0, isWeekend: false, weekendFee: 0,
                basePrice: 33.00m, duration: 70, priceRounding: 5.00m);
            Assert.AreEqual(40.00m, priceRound5);
        }

        [TestMethod]
        public void TestSessionConstructorAndSetWithRounding()
        {
            // Constructor with custom price rounding
            var session = new Session(DateOnly.FromDateTime(DateTime.Today), "Test", false, Guid.NewGuid(), null,
                durationMinutes: 90, basePrice: 35.00m,
                isOnline: true, travelAllowance: 0, isWeekendOrHoliday: false, weekendFee: 0,
                priceRounding: 1.00m, notes: null);
            Assert.AreEqual(53.00m, session.FinalPrice);

            // Set with disabled rounding
            session.Set(duration: 90, price: 35.00m, online: true, travel: 0, weekend: false, fee: 0, priceRounding: 0m);
            Assert.AreEqual(52.50m, session.FinalPrice);
        }

        [TestMethod]
        public void TestBillingDocument()
        {
            var now = DateTime.UtcNow;
            var doc = new BillingDocument(now)
            {
                Type = DocumentType.Invoice,
                SequenceNumber = 12,
                PayerId = Guid.NewGuid(),
                Tip = 15.50m,
                IrpfPercent = 15.00m
            };
            Assert.AreEqual(15.50m, doc.Tip);
            Assert.AreEqual(15.00m, doc.IrpfPercent);
            Assert.AreEqual(DocumentType.Invoice, doc.Type);
            Assert.AreEqual($"{now:MM-yyyy}-12", doc.DocumentNumber);
        }

        [TestMethod]
        public void TestConvertToSessionSummary_SplitDurationAndPricePerHour()
        {
            var date = new DateOnly(2025, 11, 12);
            var studentId = Guid.NewGuid();

            // Null duration -> IsPricePerHour = false, DurationMinutes = 0
            var sessionNullDuration = new Session(date, "Session Flat", isPaid: false, studentId, null,
                durationMinutes: null, basePrice: 50, isOnline: true, travelAllowance: 0,
                isWeekendOrHoliday: false, weekendFee: 0, priceRounding: 0.5m, null);
            var summaryNull = Helper.ConvertToSessionSummary(sessionNullDuration, "Student Name", "DOC-001");
            Assert.IsFalse(summaryNull.IsPricePerHour);
            Assert.AreEqual(0, summaryNull.DurationMinutes);

            // Non-null duration -> IsPricePerHour = true, DurationMinutes = duration
            var sessionWithDuration = new Session(date, "Session Hourly", isPaid: false, studentId, null,
                durationMinutes: 45, basePrice: 40, isOnline: true, travelAllowance: 0,
                isWeekendOrHoliday: false, weekendFee: 0, priceRounding: 0.5m, null);
            var summaryWithDuration = Helper.ConvertToSessionSummary(sessionWithDuration, "Student Name", "DOC-001");
            Assert.IsTrue(summaryWithDuration.IsPricePerHour);
            Assert.AreEqual(45, summaryWithDuration.DurationMinutes);
        }

        [TestMethod]
        public void TestCurrencyHelper()
        {
            Assert.AreEqual("EUR", CurrencyHelper.NormalizeCode(null));
            Assert.AreEqual("EUR", CurrencyHelper.NormalizeCode(""));
            Assert.AreEqual("EUR", CurrencyHelper.NormalizeCode("UNKNOWN"));
            Assert.AreEqual("USD", CurrencyHelper.NormalizeCode("usd"));

            Assert.AreEqual("€", CurrencyHelper.GetSymbol(null));
            Assert.AreEqual("$", CurrencyHelper.GetSymbol("USD"));
            Assert.AreEqual("£", CurrencyHelper.GetSymbol("GBP"));

            var esCulture = new System.Globalization.CultureInfo("es-ES");
            StringAssert.Contains(CurrencyHelper.Format(12.5m, "EUR", esCulture), "€");
            StringAssert.Contains(CurrencyHelper.Format(12.5m, "USD", esCulture), "$");
            Assert.AreEqual("€-.--", CurrencyHelper.GetPlaceholder("EUR"));
            Assert.AreEqual("$-.--", CurrencyHelper.GetPlaceholder("USD"));
        }
    }
}
