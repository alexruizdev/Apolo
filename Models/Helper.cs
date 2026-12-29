
using System.Linq.Expressions;

namespace Models
{
    public class DummyData
    {
        // ================================================================= //
        //  USER PROFILE                                                     //
        // ================================================================= //
        public static UserProfile Profile() =>
            new()
            {
                // Main information
                FullName = "Max Verstapen",
                Address = "Monaco Street",
                ZipCode = "98000",
                City = "Monaco",
                Phone = "+377 93 12 34 56",

                // Billing & Tax Details
                TaxId = "FR99999999999",
                Email = "max_verstapen@f1.com",
                BankAccount = "MC58 1122 2000 0101 2345 6789 030",
                BankName = "CMB Monaco",
                IvaPercent = 10,
                IrpfPercent = 0,
                BillingFolder = "\\somepath\\invented",

                // Billing Document Configuration
                ShowIvaDisclaimer = true,
                GenerateTicketWithInvoice = true,
                SessionTerm = string.Empty,
                ClientTerm = string.Empty,
                ShowInvoiceDateColumn = true,
                ShowInvoiceConceptColumn = true,
                ShowInvoiceClientColumn = true,
                ShowInvoiceDurationColumn = true,
                ShowInvoicePriceColumn = true,
                ShowTicketDateColumn = true,
                ShowTicketConceptColumn = true,
                ShowTicketClientColumn = true,
                ShowTicketDurationColumn = true,
                ShowTicketPriceColumn = true,

                // Proposal Configuration
                ShowProposalCancellationPolicy = true,
                ProposalCancellationPolicyTitle = "Cancellation & Operational Policy",
                ProposalCancellationPolicyItems =
                [
                    new PolicySectionItem()
                    {
                        Subtitle = "Client Cancellations",
                        Content = "Cancellations or reschedules require at least 24 hours' notice. Failure to provide this notice will result in the full session\r\nfeebeing charged."
                    },
                    new PolicySectionItem()
                    {
                        Subtitle = "Provider Cancellations & Emergencies",
                        Content = "In the event of teacher cancellation, you will have the choice to reschedule or receive a full refund for the affected\r\nsession.Technical difficulties during online sessions will be resolved by rescheduling the remainder of the session at no extra\r\ncost.",
                        Note = "Emergency situations (medical or family crises) will be handled with flexibility. Please notify me as soon as possible."
                    }
                ],

                // fees
                TravelAllowance = 10,
                WeekendFee = 20,

                // App Configuration
                DeveloperMode = true,
                PriceRounding = 0.5m
            };

        // ================================================================= //
        //  SERVICES : 6                                                     //
        // ================================================================= //
        public List<ServiceSummary> ServiceSummaries =>
            [.. Services.Select(Helper.ConvertToServiceSummary)];
        public List<Service> Services =
        [
            new Service { Name = "Math Tutoring", IsPricePerHour = true, Price = 40.00m },
            new Service { Name = "Science Tutoring", IsPricePerHour = true, Price = 45.00m },
            new Service { Name = "Language Sessions", IsPricePerHour = true, Price = 35.00m },
            new Service { Name = "Personal Coaching", IsPricePerHour = true, Price = 50.00m },
            new Service { Name = "Programming Sessions", IsPricePerHour = true, Price = 60.00m },
            new Service { Name = "Exam Preparation Package", IsPricePerHour = false, Price = 300.00m }
        ];

        // ================================================================= //
        //  PAYERS : 10 | 5                                                  //
        // ================================================================= //
        public List<PayerOption> PayerOptions => [.. Payers.Select(Helper.ConvertToPayerOption)];
        public List<PayerOption> PayerOptionsByUnbilledSessions ()
        {
            List<PayerOption> result = [];
            foreach (var p in Payers)
            {
                List<Guid> ids = [.. Clients.Where(s => s.PayerId == p.Id).Select(s => s.Id)];
                int count = Sessions.Count(l => !l.IsPaid && l.BillingDocumentId == null && ids.Contains(l.ClientId));
                result.Add(Helper.ConvertToPayerOptionWithCount(p, count));
            }
            return result;
        }

        public List<PayerActivityInfo> PayerActivities()
        {
            List<PayerActivityInfo> result = [];
            foreach (var p in Payers)
            {
                List<Guid> ids = [.. Clients.Where(s => s.PayerId == p.Id).Select(s => s.Id)];
                List<Session> sessions = [.. Sessions.Where(l => ids.Contains(l.ClientId))];
                result.Add(Helper.ConvertToPayerActivityInfo(p, sessions));
            }
            return result;
        }
        public List<PayerSummary> PayerSummaries()
        {
            List<PayerSummary> result = [];
            foreach (var p in Payers)
            {
                List<Guid> ids = [.. Clients.Where(s => s.PayerId == p.Id).Select(s => s.Id)];
                List<Session> sessions = [.. Sessions.Where(l => ids.Contains(l.ClientId))];
                var outstanding = sessions.Where(l => !l.IsPaid).Sum(l => l.FinalPrice);
                result.Add(Helper.ConvertToPayerSummary(p, outstanding));
            }
            return result;
        }
        public List<Payer> Payers =
        [
            //  2 Clients - 3 Bills
            new Payer { FirstName = "John", LastName = "Doe", Address = "123 Main St", ZipCode = "10001", City = "New York", TaxId = "TX123456" },
            //  2 Clients - 3 Bills
            new Payer { FirstName = "Jane", LastName = "Smith", Address = "456 Oak Ave", ZipCode = "90001", City = "Los Angeles", TaxId = "TX654321" },
            //  1 Clients - 3 Bills
            new Payer { FirstName = "Carlos", LastName = "Gomez", Address = "Calle Mayor 10", ZipCode = "28001", City = "Madrid", TaxId = "ES12345678A" },
            //  1 Clients - 3 Bills
            new Payer { FirstName = "Maria", LastName = "Lopez", Address = "Av. Diagonal 200", ZipCode = "08018", City = "Barcelona", TaxId = "ES87654321B" },
            //  1 Clients - 3 Bills
            new Payer { FirstName = "Luca", LastName = "Rossi", Address = "Via Roma 15", ZipCode = "00100", City = "Rome", TaxId = "IT11223344" },
            //  1 Clients - 3 Bills
            new Payer { FirstName = "Emma", LastName = "Brown", Address = "789 Pine Rd", ZipCode = "SW1A 1AA", City = "London", TaxId = "UK998877" },
            //  1 Clients - 3 Bills
            new Payer { FirstName = "Noah", LastName = "Müller", Address = "Hauptstrasse 5", ZipCode = "10115", City = "Berlin", TaxId = "DE55667788" },
            //  1 Clients - 3 Bills
            new Payer { FirstName = "Olivia", LastName = "Dubois", Address = "12 Rue de Rivoli", ZipCode = "75001", City = "Paris", TaxId = "FR44556677" },
            //  0 Clients - 0 Bills
            new Payer { FirstName = "Isabel", LastName = "Fernandez", Address = "Calle Gran Via 45", ZipCode = "28013", City = "Madrid", TaxId = "ES99887766C" },
            //  1 Clients - 0 Bills
            new Payer { FirstName = "David", LastName = "Garcia", Address = "Calle Alcalá 120", ZipCode = "28009", City = "Madrid", TaxId = "ES11223344D" }
        ];
        public List<PayerOption> ArchivePayerOptions => [.. ArchivePayers.Select(Helper.ConvertToPayerOption)];
        public List<Payer> ArchivePayers =
        [
            new Payer { FirstName = "Aiden", LastName = "Clark", Address = "742 Evergreen Terrace", ZipCode = "60601", City = "Chicago", TaxId = "US44556677" },
            new Payer { FirstName = "Sofia", LastName = "Martinez", Address = "Av. Reforma 350", ZipCode = "06500", City = "Mexico City", TaxId = "MX99882211" },
            new Payer { FirstName = "Yuki", LastName = "Tanaka", Address = "1-2-3 Shibuya", ZipCode = "150-0002", City = "Tokyo", TaxId = "JP55443322" },
            new Payer { FirstName = "Oliver", LastName = "Wilson", Address = "25 King Street", ZipCode = "M5H 1A1", City = "Toronto", TaxId = "CA22334455" },
            new Payer { FirstName = "Fatima", LastName = "Al-Farsi", Address = "Al Wahda Street 18", ZipCode = "00000", City = "Dubai", TaxId = "AE77665544" }
        ];

        // ================================================================= //
        //  CLIENTS : 11 | 8                                                //
        // ================================================================= //
        public List<ClientOption> ClientOptions => [.. Clients.Select(Helper.ConvertToClientOption)];
        public List<ClientSummary> ClientSummaries => [.. Clients.Select(s => Helper.ConvertToClientSummary(
            s, Payers.First(p => p.Id == s.PayerId)))];
        public List<Client> Clients;

        public List<ClientOption> ArchiveClientOptions => [.. ArchiveClients.Select(Helper.ConvertToClientOption)];
        public List<ClientSummary> ArchiveClientSummaries => [.. ArchiveClients.Select(s => Helper.ConvertToClientSummary(
            s, ArchivePayers.First(p => p.Id == s.PayerId)))];
        public List<Client> ArchiveClients;

        // ================================================================= //
        //  SPECIFICATIONS : 10                                              //
        // ================================================================= //
        // Travel (10) Weekend (5)
        public static decimal Specification1FinalPrice => 40m;
        public static decimal Specification2FinalPrice => 152.5m;
        public static decimal Specification3FinalPrice => 45m;
        public static decimal Specification4FinalPrice => 270m;
        public static decimal Specification5FinalPrice => 300;
        public static decimal Specification6FinalPrice => 26.5m;
        public static decimal Specification7FinalPrice => 65;
        public static decimal Specification8FinalPrice => 300;
        public static decimal Specification9FinalPrice => 40;
        public static decimal Specification10FinalPrice => 60;
        public List<SpecificationOption> SpecificationOptions => [.. Specifications.Select(Helper.ConvertToSpecificationOption)];
        public List<SpecificationSummary> SpecificationSummaries => [.. Specifications.Select(spec => Helper.ConvertToSpecificationSummary(
            spec, Clients.First(client => client.Id == spec.ClientId), Services.First(service => service.Id == spec.ServiceId)))];
        public List<Specification> Specifications;

        // ================================================================= //
        //  INVOICES : 24 | 10                                               //
        // ================================================================= //
        public List<BillSummary> BillSummaries => [.. Bills.Select(Helper.ConverToBillSumary)];
        public List<BillSummary> ArchiveBillSummaries => [.. ArchiveBills.Select(Helper.ConverToBillSumary)];
        public List<BillingDocument> Bills;
        public List<BillingDocument> ArchiveBills;

        // ================================================================= //
        //  SESSIONS : 44 | 23                                                //
        // ================================================================= //
        public List<SessionLine> SessionLinesByPayer (Guid payerId)
        {
            List<Guid> ids = [.. Clients.Where(s => s.PayerId == payerId).Select(s => s.Id)];

            return [.. Sessions
                .Where(l => ids.Contains(l.ClientId))
                .Select(l => Helper.ConvertToSessionLine(l, Clients.First(s => s.Id == l.ClientId)))];
        }
        public List<SessionLine> SessionsLinesByBill (Guid billId)
            => [.. Sessions.Where(l => l.BillingDocumentId == billId).Select(l => Helper.ConvertToSessionLine(l, Clients.First(s => s.Id == l.ClientId)))];
        public List<SessionSummary> SessionSummaries =>
            [.. Sessions.Select(l => Helper.ConvertToSessionSummary(l, 
                Clients.FirstOrDefault(s => s.Id == l.ClientId)?.FullName ?? string.Empty, 
                Bills.FirstOrDefault(b => b.Id == l.BillingDocumentId)?.DocumentNumber ?? string.Empty))];
        public List<Session> Sessions;
        public List<Session> ArchiveSessions;

        // ================================================================= //
        //  CONSTRUCTOR                                                      //
        // ================================================================= //

        public DummyData()
        {
            // Payers 
            Clients =
            [
                new Client { FirstName = "Alice", LastName = "Doe", PayerId = Payers[0].Id }, // John Doe 
                new Client { FirstName = "Bob", LastName = "Doe", PayerId = Payers[0].Id }, // John Doe
                new Client { FirstName = "Charlie", LastName = "Smith", PayerId = Payers[1].Id }, // Jane Smith
                new Client { FirstName = "Diana", LastName = "Smith", PayerId = Payers[1].Id }, // Jane Smith
                new Client { FirstName = "Luis", LastName = "Gomez", PayerId = Payers[2].Id }, // Carlos Gomez
                new Client { FirstName = "Sofia", LastName = "Lopez", PayerId = Payers[3].Id }, // Maria Lopez
                new Client { FirstName = "Marco", LastName = "Rossi", PayerId = Payers[4].Id }, // Luca Rossi
                new Client { FirstName = "Emily", LastName = "Brown", PayerId = Payers[5].Id }, // Emma Brown
                new Client { FirstName = "Leon", LastName = "Müller", PayerId = Payers[6].Id }, // Noah Muller
                new Client { FirstName = "Chloe", LastName = "Dubois", PayerId = Payers[7].Id }, // Olivia Dubois
                new Client { FirstName = "Lucia", LastName = "Garcia", PayerId = Payers[9].Id } // David Garcia
            ];

            ArchiveClients =
            [
                // Aiden Clarck
                new Client { FirstName = "Ethan", LastName = "Clark", PayerId = ArchivePayers[0].Id },
                new Client { FirstName = "Mia", LastName = "Clark", PayerId = ArchivePayers[0].Id },
                new Client { FirstName = "Lucas", LastName = "Clark", PayerId = ArchivePayers[0].Id },

                // Sofia Martinez
                new Client { FirstName = "Valentina", LastName = "Martinez", PayerId = ArchivePayers[1].Id },
                new Client { FirstName = "Diego", LastName = "Martinez", PayerId = ArchivePayers[1].Id },

                new Client { FirstName = "Hana", LastName = "Tanaka", PayerId = ArchivePayers[2].Id }, // Yuki Tanaza
                new Client { FirstName = "Noah", LastName = "Wilson", PayerId = ArchivePayers[3].Id }, // Oliver Wilson
                new Client { FirstName = "Layla", LastName = "Al-Farsi", PayerId = ArchivePayers[4].Id } // Fatima Al-Farsi
            ];

            Specifications =
            [
                // #5 - 1h Online - Base: 40 - Total: 40
                new Specification { Name = "Math Tutoring - Alice", ClientId = Clients[0].Id, ServiceId = Services[0].Id, DurationMinutes = 60, Price = null, IsOnline = true, IsWeekendOrHoliday = false, UsageCount = 5 },
                // #3 - 1h 30 min Weekend - Base: 75 - Total: 152.5
                new Specification { Name = "Science Tutoring - Bob", ClientId = Clients[1].Id, ServiceId = Services[1].Id, DurationMinutes = 90, Price = 75.00m, IsOnline = false, IsWeekendOrHoliday = true, UsageCount = 3 },
                // #8 - 1h Online - Base: 35 - Total: 45
                new Specification { Name = "English Sessions - Charlie", ClientId = Clients[2].Id, ServiceId = Services[2].Id, DurationMinutes = 60, Price = null, IsOnline = true, IsWeekendOrHoliday = false, UsageCount = 8 },
                // #2 - 2h Weekend - Base: 120 - Total: 270
                new Specification { Name = "Physics Coaching - Diana", ClientId = Clients[3].Id, ServiceId = Services[1].Id, DurationMinutes = 120, Price = 120.00m, IsOnline = false, IsWeekendOrHoliday = true, UsageCount = 2 },
                // #6 - Flat Rate Online - Base: 300 - Total: 300
                new Specification { Name = "Programming Basics - Luis", ClientId = Clients[4].Id, ServiceId = Services[5].Id, DurationMinutes = 0, Price = null, IsOnline = true, IsWeekendOrHoliday = false, UsageCount = 6 },
                // #10 - 45 min Online - Base: 35 - Total: 26.5
                new Specification { Name = "Spanish Practice - Sofia", ClientId = Clients[5].Id, ServiceId = Services[0].Id, DurationMinutes = 45, Price = 35.00m, IsOnline = true, IsWeekendOrHoliday = false, UsageCount = 10 },
                // #4 - 1h Weekend - Base: 50 - Total: 65
                new Specification { Name = "Fitness Session - Marco", ClientId = Clients[6].Id, ServiceId = Services[3].Id, DurationMinutes = 60, Price = null, IsOnline = false, IsWeekendOrHoliday = true, UsageCount = 4 },
                // #1 - 2h Online - Base: 150 - Total: 300
                new Specification { Name = "Business Coaching - Emily", ClientId = Clients[7].Id, ServiceId = Services[1].Id, DurationMinutes = 120, Price = 150.00m, IsOnline = true, IsWeekendOrHoliday = false, UsageCount = 1 },
                // #7 - 1h Online - Base: 40 - Total: 40
                new Specification { Name = "German Sessions - Leon", ClientId = Clients[8].Id, ServiceId = Services[0].Id, DurationMinutes = 60, Price = null, IsOnline = true, IsWeekendOrHoliday = false, UsageCount = 7 },
                // #9 - 1h Online Weekend - Base: 55 - Total: 60
                new Specification { Name = "French Sessions - Chloe", ClientId = Clients[9].Id, ServiceId = Services[0].Id, DurationMinutes = 60, Price = 55.00m, IsOnline = true, IsWeekendOrHoliday = true, UsageCount = 9 }
            ];

            Bills =
            [
                new BillingDocument(new DateTime(2024, 06, 30)) { Type = DocumentType.Invoice, SequenceNumber = 04, PayerId = Payers[0].Id }, // John Doe
                new BillingDocument(new DateTime(2025, 02, 28)) { Type = DocumentType.Invoice, SequenceNumber = 01, PayerId = Payers[0].Id }, // John Doe
                new BillingDocument(new DateTime(2025, 10, 31)) { Type = DocumentType.Ticket,  SequenceNumber = 07, PayerId = Payers[0].Id }, // John Doe

                new BillingDocument(new DateTime(2024, 07, 31)) { Type = DocumentType.Invoice, SequenceNumber = 05, PayerId = Payers[1].Id }, // Jane Smith
                new BillingDocument(new DateTime(2025, 03, 31)) { Type = DocumentType.Invoice, SequenceNumber = 02, PayerId = Payers[1].Id },// Jane Smith
                new BillingDocument(new DateTime(2025, 11, 30)) { Type = DocumentType.Invoice, SequenceNumber = 08, PayerId = Payers[1].Id },// Jane Smith

                new BillingDocument(new DateTime(2024, 08, 31)) { Type = DocumentType.Ticket,  SequenceNumber = 01, PayerId = Payers[2].Id }, // Carlos Gomez
                new BillingDocument(new DateTime(2025, 04, 30)) { Type = DocumentType.Ticket,  SequenceNumber = 04, PayerId = Payers[2].Id }, // Carlos Gomez
                new BillingDocument(new DateTime(2025, 12, 31)) { Type = DocumentType.Invoice, SequenceNumber = 09, PayerId = Payers[2].Id }, // Carlos Gomez

                new BillingDocument(new DateTime(2024, 09, 30)) { Type = DocumentType.Invoice, SequenceNumber = 07, PayerId = Payers[3].Id }, // Maria Lopez
                new BillingDocument(new DateTime(2025, 05, 31)) { Type = DocumentType.Invoice, SequenceNumber = 03, PayerId = Payers[3].Id }, // Maria Lopez
                new BillingDocument(new DateTime(2026, 01, 31)) { Type = DocumentType.Ticket,  SequenceNumber = 01, PayerId = Payers[3].Id }, // Maria Lopez

                new BillingDocument(new DateTime(2024, 10, 31)) { Type = DocumentType.Ticket,  SequenceNumber = 03, PayerId = Payers[4].Id }, // Luca Rossi
                new BillingDocument(new DateTime(2025, 06, 30)) { Type = DocumentType.Invoice, SequenceNumber = 05, PayerId = Payers[4].Id }, // Luca Rossi
                new BillingDocument(new DateTime(2026, 02, 28)) { Type = DocumentType.Invoice, SequenceNumber = 01, PayerId = Payers[4].Id }, // Luca Rossi

                new BillingDocument(new DateTime(2024, 11, 30)) { Type = DocumentType.Invoice, SequenceNumber = 08, PayerId = Payers[5].Id }, // Emma Brown
                new BillingDocument(new DateTime(2025, 07, 31)) { Type = DocumentType.Ticket,  SequenceNumber = 06, PayerId = Payers[5].Id }, // Emma Brown
                new BillingDocument(new DateTime(2026, 03, 31)) { Type = DocumentType.Invoice, SequenceNumber = 02, PayerId = Payers[5].Id }, // Emma Brown

                new BillingDocument(new DateTime(2024, 12, 31)) { Type = DocumentType.Invoice, SequenceNumber = 09, PayerId = Payers[6].Id }, // Noah Muller
                new BillingDocument(new DateTime(2025, 08, 31)) { Type = DocumentType.Invoice, SequenceNumber = 06, PayerId = Payers[6].Id }, // Noah Muller
                new BillingDocument(new DateTime(2026, 04, 30)) { Type = DocumentType.Ticket,  SequenceNumber = 02, PayerId = Payers[6].Id }, // Noah Muller

                new BillingDocument(new DateTime(2025, 01, 31)) { Type = DocumentType.Ticket,  SequenceNumber = 01, PayerId = Payers[7].Id }, // Olivia Dubois
                new BillingDocument(new DateTime(2025, 09, 30)) { Type = DocumentType.Invoice, SequenceNumber = 07, PayerId = Payers[7].Id }, // Olivia Dubois
                new BillingDocument(new DateTime(2026, 05, 31)) { Type = DocumentType.Invoice, SequenceNumber = 03, PayerId = Payers[7].Id }, // Olivia Dubois
            ];

            ArchiveBills =
            [
                new BillingDocument(new DateTime(2024, 03, 15)) { Type = DocumentType.Invoice, SequenceNumber = 01, PayerId = ArchivePayers[0].Id }, // Aiden Clarck
                new BillingDocument(new DateTime(2025, 12, 15)) { Type = DocumentType.Ticket,  SequenceNumber = 08, PayerId = ArchivePayers[0].Id }, // Aiden Clarck

                new BillingDocument(new DateTime(2024, 04, 30)) { Type = DocumentType.Invoice, SequenceNumber = 02, PayerId = ArchivePayers[1].Id }, // Sofia Martinez
                new BillingDocument(new DateTime(2025, 03, 30)) { Type = DocumentType.Ticket,  SequenceNumber = 02, PayerId = ArchivePayers[1].Id },// Sofia Martinez

                new BillingDocument(new DateTime(2024, 05, 30)) { Type = DocumentType.Invoice, SequenceNumber = 03, PayerId = ArchivePayers[2].Id }, // Yuki Tanaza
                new BillingDocument(new DateTime(2025, 04, 30)) { Type = DocumentType.Ticket,  SequenceNumber = 03, PayerId = ArchivePayers[2].Id }, // Yuki Tanaza

                new BillingDocument(new DateTime(2024, 09, 15)) { Type = DocumentType.Invoice, SequenceNumber = 06, PayerId = ArchivePayers[3].Id }, // Oliver Wilson
                new BillingDocument(new DateTime(2025, 05, 30)) { Type = DocumentType.Ticket,  SequenceNumber = 05, PayerId = ArchivePayers[3].Id }, // Oliver Wilson

                new BillingDocument(new DateTime(2024, 10, 15)) { Type = DocumentType.Ticket,  SequenceNumber = 02, PayerId = ArchivePayers[4].Id }, // Fatima Al-Farsi
                new BillingDocument(new DateTime(2025, 06, 15)) { Type = DocumentType.Invoice, SequenceNumber = 04, PayerId = ArchivePayers[4].Id }, // Fatima Al-Farsi
            ];

            Sessions =
            [
                // ----------- date --- yyyy  mm  dd -- session name --------------- paid -- client ------- bill --------  min --- price - online travel - hols - fee - rounding - notes

                new Session(new DateOnly(2024, 06, 10), "Math Tutoring - Alice",     true,   Clients[0].Id, Bills[0].Id,   60,     40.00m, true,   5,      false,  0,      0.5m,   null), // John Doe      - 40
                new Session(new DateOnly(2024, 06, 15), "Science Tutoring - Bob",    true,   Clients[1].Id, Bills[0].Id,   90,     45.00m, false,  5,      true,   0,      0.5m,   null), // John Doe      - 72.5 
                new Session(new DateOnly(2024, 10, 05), "Math Tutoring - Alice",     true,   Clients[0].Id, Bills[1].Id,   60,     42.00m, true,   5,      false,  0,      0.5m,   null), // John Doe      - 42
                new Session(new DateOnly(2024, 10, 20), "Science Tutoring - Bob",    true,   Clients[1].Id, Bills[1].Id,   90,     45.00m, false,  5,      false,  0,      0.5m,   null), // John Doe      - 72.5
                new Session(new DateOnly(2025, 03, 05), "Math Tutoring - Alice",     true,   Clients[0].Id, Bills[2].Id,   90,     40.00m, true,   7.5m,   false,  0,      0.5m,   null), // John Doe      - 60
                new Session(new DateOnly(2025, 03, 20), "Science Tutoring - Bob",    true,   Clients[1].Id, Bills[2].Id,   60,     45.00m, false,  7.5m,   false,  0,      0.5m,   null), // John Doe      - 52.5
                new Session(new DateOnly(2025, 08, 03), "Math Tutoring - Alice",     true,   Clients[0].Id, Bills[2].Id,   60,     42.00m, true,   7.5m,   false,  0,      0.5m,   null), // John Doe      - 42
                new Session(new DateOnly(2025, 08, 18), "Science Tutoring - Bob",    true,   Clients[1].Id, Bills[2].Id,   90,     45.00m, false,  7.5m,   true,   0,      0.5m,   null), // John Doe      - 75

                new Session(new DateOnly(2024, 07, 01), "English Sessions - Charlie", true,   Clients[2].Id, Bills[3].Id,   60,     35.00m, true,   5,      false,  0,      0.5m,   null), // Jane Smith    - 35
                new Session(new DateOnly(2024, 07, 12), "Physics Coaching - Diana",  true,   Clients[3].Id, Bills[3].Id,   120,    45.00m, false,  5,      true,   0,      0.5m,   null), // Jane Smith    - 95
                new Session(new DateOnly(2024, 11, 01), "English Sessions - Charlie", true,   Clients[2].Id, Bills[4].Id,   60,     35.00m, true,   5,      false,  0,      0.5m,   null), // Jane Smith    - 35
                new Session(new DateOnly(2024, 11, 15), "Physics Coaching - Diana",  true,   Clients[3].Id, Bills[4].Id,   120,    48.00m, false,  5,      true,   0,      0.5m,   null), // Jane Smith    - 101 
                new Session(new DateOnly(2025, 04, 02), "English Sessions - Charlie", true,   Clients[2].Id, Bills[5].Id,   60,     35.00m, true,   7.5m,   false,  0,      0.5m,   null), // Jane Smith    - 35
                new Session(new DateOnly(2025, 04, 15), "Physics Coaching - Diana",  true,   Clients[3].Id, Bills[5].Id,   120,    50.00m, false,  7.5m,   true,   0,      0.5m,   null), // Jane Smith    - 107.5
                new Session(new DateOnly(2025, 09, 01), "English Sessions - Charlie", true,   Clients[2].Id, Bills[5].Id,   60,     35.00m, true,   7.5m,   false,  0,      0.5m,   null), // Jane Smith    - 35  
                new Session(new DateOnly(2025, 09, 15), "Physics Coaching - Diana",  true,   Clients[3].Id, Bills[5].Id,   120,    50.00m, false,  7.5m,   true,   0,      0.5m,   null), // Jane Smith    - 107.5

                new Session(new DateOnly(2024, 07, 20), "Programming Basics - Luis", true,   Clients[4].Id, Bills[6].Id,   90,     60.00m, true,   5,      false,  0,      0.5m,   null), // Carlos Gomez  - 90
                new Session(new DateOnly(2024, 12, 01), "Programming Basics - Luis", true,   Clients[4].Id, Bills[7].Id,   90,     60.00m, true,   5,      false,  0,      0.5m,   null), // Carlos Gomez  - 90  
                new Session(new DateOnly(2025, 05, 3), "Programming Basics - Luis",  true,   Clients[4].Id, Bills[8].Id,   90,     60.00m, true,   7.5m,   false,  0,      0.5m,   null), // Carlos Gomez  - 90
                new Session(new DateOnly(2026, 01, 10), "Programming Basics - Luis", false,  Clients[4].Id, null,          90,     60.00m, true,   5,      false,  5,      0.5m,   null), // Carlos Gomez  - 90

                new Session(new DateOnly(2024, 08, 05), "Spanish Practice - Sofia",  true,   Clients[5].Id, Bills[9].Id,   null,   35.00m, true,   5,      false,  0,      0.5m,   null), // Maria Lopez   - 35
                new Session(new DateOnly(2024, 12, 18), "Spanish Practice - Sofia",  true,   Clients[5].Id, Bills[10].Id,  null,   35.00m, true,   5,      false,  0,      0.5m,   null), // Maria Lopez   - 35
                new Session(new DateOnly(2025, 05, 18), "Spanish Practice - Sofia",  true,   Clients[5].Id, Bills[10].Id,  null,   35.00m, true,   7.5m,   false,  0,      0.5m,   null), // Maria Lopez   - 35
                new Session(new DateOnly(2026, 01, 25), "Spanish Practice - Sofia",  false,  Clients[5].Id, Bills[11].Id,  null,   35.00m, true,   10,     false,  5,      0.5m,   null), // Maria Lopez   - 35

                new Session(new DateOnly(2024, 08, 18), "Fitness Session - Marco",   true,   Clients[6].Id, Bills[12].Id,   60,     50.00m, false,  5,      true,   0,      0.5m,   null), // Luca Rossi    - 55
                new Session(new DateOnly(2025, 01, 05), "Fitness Session - Marco",   true,   Clients[6].Id, Bills[13].Id,   60,     50.00m, false,  7.5m,   false,  0,      0.5m,   null), // Luca Rossi    - 57.5
                new Session(new DateOnly(2025, 06, 02), "Fitness Session - Marco",   true,   Clients[6].Id, Bills[13].Id,   60,     50.00m, false,  7.5m,   true,   0,      0.5m,   null), // Luca Rossi    - 57.5
                new Session(new DateOnly(2026, 02, 05), "Fitness Session - Marco",   false,  Clients[6].Id, Bills[14].Id,   60,     50.00m, false,  10,     true,   5,      0.5m,   null), // Luca Rossi    - 65  

                new Session(new DateOnly(2024, 09, 02), "Business Coaching - Emily", true,   Clients[7].Id, Bills[15].Id,   120,    50.00m, true,   5,      false,  0,      0.5m,   null), // Emma Brown    - 100
                new Session(new DateOnly(2025, 01, 15), "Business Coaching - Emily", true,   Clients[7].Id, Bills[16].Id,   120,    55.00m, true,   7.5m,   false,  0,      0.5m,   null), // Emma Brown    - 110
                new Session(new DateOnly(2025, 06, 20), "Business Coaching - Emily", true,   Clients[7].Id, Bills[16].Id,   120,    55.00m, true,   7.5m,   false,  0,      0.5m,   null), // Emma Brown    - 110
                new Session(new DateOnly(2026, 02, 20), "Business Coaching - Emily", false,  Clients[7].Id, Bills[17].Id,   120,    55.00m, true,   10,     false,  5,      0.5m,   null), // Emma Brown    - 110

                new Session(new DateOnly(2024, 09, 10), "German Sessions - Leon",     true,   Clients[8].Id, Bills[18].Id,   60,     35.00m, true,   5,      false,  0,      0.5m,   null), // Noah Muller   - 35
                new Session(new DateOnly(2025, 02, 02), "German Sessions - Leon",     true,   Clients[8].Id, Bills[19].Id,   60,     35.00m, true,   7.5m,   false,  0,      0.5m,   null), // Noah Muller   - 35
                new Session(new DateOnly(2025, 07, 05), "German Sessions - Leon",     true,   Clients[8].Id, Bills[19].Id,   60,     35.00m, true,   7.5m,   false,  0,      0.5m,   null), // Noah Muller   - 35
                new Session(new DateOnly(2026, 03, 05), "German Sessions - Leon",     false,  Clients[8].Id, Bills[20].Id,   60,     35.00m, true,   10,     false,  5,      0.5m,   null), // Noah Muller   - 35

                new Session(new DateOnly(2024, 09, 25), "French Sessions - Chloe",    true,   Clients[9].Id, Bills[21].Id,   60,     35.00m, false,  5,      true,   0,      0.5m,   null), // Olivia Dubois - 40
                new Session(new DateOnly(2025, 02, 18), "French Sessions - Chloe",    true,   Clients[9].Id, Bills[22].Id,   60,     35.00m, false,  7.5m,   true,   0,      0.5m,   null), // Olivia Dubois - 42.5
                new Session(new DateOnly(2025, 07, 22), "French Sessions - Chloe",    true,   Clients[9].Id, Bills[22].Id,   60,     35.00m, false,  7.5m,   true,   0,      0.5m,   null), // Olivia Dubois - 42.5
                new Session(new DateOnly(2026, 03, 18), "French Sessions - Chloe",    false,  Clients[9].Id, Bills[23].Id,   60,     35.00m, false,  10,     true,   5,      0.5m,   null), // Olivia Dubois - 50

                new Session(new DateOnly(2026, 04, 01), "French Sessions - Chloe",    false,  Clients[9].Id, null,           60,     37.5m, false,  10,      true,   5,      0.5m,   null), // Olivia Dubois - 52.5
                new Session(new DateOnly(2026, 04, 10), "French Sessions - Chloe",    false,  Clients[9].Id, null,           60,     37.5m, false,  10,      true,   5,      0.5m,   null), // Olivia Dubois - 52.5
                new Session(new DateOnly(2026, 04, 15), "French Sessions - Chloe",    false,  Clients[9].Id, null,           60,     37.5m, false,  10,      true,   5,      0.5m,   null), // Olivia Dubois - 52.5
                new Session(new DateOnly(2026, 04, 23), "French Sessions - Chloe",    false,  Clients[9].Id, null,           60,     37.5m, false,  10,      true,   5,      0.5m,   null), // Olivia Dubois - 52.5
            ];

            ArchiveSessions =
            [
                // ----------- date --- yyyy  mm  dd -- session name ------------------- paid -- client ------------- bill -------------- p/h ---  min --- price - online travel -- hols - fee - rounding -- notes
                new Session(new DateOnly(2024, 03, 10), "Math Tutoring - Ethan",         true,  ArchiveClients[0].Id, ArchiveBills[0].Id,     60,     37.5m,  true,   5,      false,  0,    0.5m, null), // Aiden Clarck
                new Session(new DateOnly(2024, 03, 15), "Science Tutoring - Mia",        true,  ArchiveClients[1].Id, ArchiveBills[0].Id,     90,     29.5m,  false,  5,      true,   0,    0.5m, null), // Aiden Clarck
                new Session(new DateOnly(2024, 03, 05), "Chemist Tutoring - Lucas",      true,  ArchiveClients[2].Id, ArchiveBills[0].Id,     60,     42.00m, true,   5,      false,  0,    0.5m, null), // Aiden Clarck
                new Session(new DateOnly(2025, 06, 10), "Math Tutoring - Ethan",         true,  ArchiveClients[0].Id, ArchiveBills[1].Id,     60,     37.5m,  true,   7.5m,   false,  0,    0.5m, null), // Aiden Clarck
                new Session(new DateOnly(2025, 06, 15), "Science Tutoring - Mia",        true,  ArchiveClients[1].Id, ArchiveBills[1].Id,     90,     29.5m,  false,  7.5m,   true,   0,    0.5m, null), // Aiden Clarck
                new Session(new DateOnly(2025, 10, 05), "Chemist Tutoring - Lucar",      true,  ArchiveClients[2].Id, ArchiveBills[1].Id,     60,     42.00m, true,   7.5m,   false,  0,    0.5m, null), // Aiden Clarck

                new Session(new DateOnly(2024, 04, 01), "English Sessions - Valentina",   true,  ArchiveClients[3].Id, ArchiveBills[2].Id,     60,     35.00m, true,   5,      false,  0,    0.5m, null), // Sofia Martinez
                new Session(new DateOnly(2024, 03, 12), "English Sessions - Diego",       true,  ArchiveClients[4].Id, ArchiveBills[2].Id,     120,    29.5m,  false,  5,      true,   0,    0.5m, null), // Sofia Martinez
                new Session(new DateOnly(2024, 01, 01), "English Sessions - Valentina",   true,  ArchiveClients[3].Id, ArchiveBills[2].Id,     60,     35.00m, true,   5,      false,  0,    0.5m, null), // Sofia Martinez
                new Session(new DateOnly(2024, 02, 15), "English Sessions - Diego",       true,  ArchiveClients[4].Id, ArchiveBills[2].Id,     120,    48.00m, false,  5,      true,   0,    0.5m, null), // Sofia Martinez
                new Session(new DateOnly(2025, 04, 02), "English Sessions - Valentina",   true,  ArchiveClients[3].Id, ArchiveBills[3].Id,     60,     35.00m, true,   7.5m,   false,  0,    0.5m, null), // Sofia Martinez
                new Session(new DateOnly(2025, 04, 15), "English Sessions - Diego",       true,  ArchiveClients[4].Id, ArchiveBills[3].Id,     120,    50.00m, false,  7.5m,   true,   0,    0.5m, null), // Sofia Martinez
                new Session(new DateOnly(2025, 09, 01), "English Sessions - Valentina",   true,  ArchiveClients[3].Id, ArchiveBills[3].Id,     60,     35.00m, true,   7.5m,   false,  0,    0.5m, null), // Sofia Martinez
                new Session(new DateOnly(2025, 09, 15), "English Sessions - Diego",       true,  ArchiveClients[4].Id, ArchiveBills[3].Id,     120,    50.00m, false,  7.5m,   true,   0,    0.5m, null), // Sofia Martinez

                new Session(new DateOnly(2024, 07, 20), "Programming Basics - Hana",     true,  ArchiveClients[5].Id, ArchiveBills[4].Id,     90,     60.00m, true,   5,      false,  0,    0.5m, null), // Yuki Tanaza
                new Session(new DateOnly(2024, 12, 01), "Programming Basics - Hana",     true,  ArchiveClients[5].Id, ArchiveBills[4].Id,     90,     60.00m, true,   5,      false,  0,    0.5m, null), // Yuki Tanaza
                new Session(new DateOnly(2025, 05, 03), "Programming Basics - Hana",     true,  ArchiveClients[5].Id, ArchiveBills[5].Id,     90,     60.00m, true,   7.5m,   false,  0,    0.5m, null), // Yuki Tanaza

                new Session(new DateOnly(2024, 08, 05), "Spanish Practice - Noah",       true,  ArchiveClients[6].Id, ArchiveBills[6].Id,    null,   35.00m, true,   5,      false,  0,    0.5m, null), // Oliver Wilson
                new Session(new DateOnly(2024, 12, 18), "Spanish Practice - Noah",       true,  ArchiveClients[6].Id, ArchiveBills[6].Id,    null,   35.00m, true,   5,      false,  0,    0.5m, null), // Oliver Wilson
                new Session(new DateOnly(2025, 05, 18), "Spanish Practice - Noah",       true,  ArchiveClients[6].Id, ArchiveBills[7].Id,    null,   35.00m, true,   7.5m,   false,  0,    0.5m, null), // Oliver Wilson

                new Session(new DateOnly(2024, 08, 18), "Fitness Session - Layla",       true,  ArchiveClients[7].Id, ArchiveBills[8].Id,     60,     50.00m, false,  5,      true,   0,    0.5m, null), // Fatima Al-Farsi
                new Session(new DateOnly(2025, 01, 05), "Fitness Session - Layla",       true,  ArchiveClients[7].Id, ArchiveBills[9].Id,     60,     50.00m, false,  7.5m,   false,  0,    0.5m, null), // Fatima Al-Farsi
                new Session(new DateOnly(2025, 06, 02), "Fitness Session - Layla",       true,  ArchiveClients[7].Id, ArchiveBills[9].Id,     60,     50.00m, false,  7.5m,   true,   0,    0.5m, null), // Fatima Al-Farsi
            ];
        }

    }
    public static class Helper
    {
        public static string GetFullName(string firstName, string lastName) => $"{firstName} {lastName}".Trim();

        // Service
        public static ServiceSummary ConvertToServiceSummary(Service service) =>
            new(service.Id, service.Name, service.IsPricePerHour, service.Price);

        public static Expression<Func<Service, ServiceSummary>> AsServiceSummary =>
            s => ConvertToServiceSummary(s);

        // Payer
        public static PayerOption ConvertToPayerOption(Payer payer) =>
            new(payer.Id, payer.FullName);

        public static PayerOption ConvertToPayerOptionWithCount(Payer p, int c) =>
            new(p.Id, c > 0
                ? $"{p.FirstName} {p.LastName} - {c} session{(c == 1 ? "" : "s")}"
                : $"{p.FirstName} {p.LastName}");

        public static PayerActivityInfo ConvertToPayerActivityInfo(Payer payer, List<Session> sessions)
            => new()
            {
                PayerId = payer.Id,
                PayerName = payer.FullName,
                LastSessionDate = sessions.Max(l => (DateOnly?)l.Date)
            };

        public static PayerSummary ConvertToPayerSummary(Payer payer, decimal outstanding) =>
            new(payer.Id, payer.FirstName, payer.LastName, outstanding, payer.Address, payer.ZipCode, payer.City, payer.TaxId);

        // Clients
        public static ClientOption ConvertToClientOption(Client client) =>
            new(client.Id, client.FullName);

        public static ClientSummary ConvertToClientSummary(Client s, Payer p) =>
            new(s.Id, s.FirstName, s.LastName, p.Id, p.FullName);

        // Specifications
        public static SpecificationOption ConvertToSpecificationOption(Specification s)
            => new(s.Id, s.Name, s.ServiceId, s.Price, s.DurationMinutes ?? 0, s.IsOnline, s.IsWeekendOrHoliday);

        public static SpecificationSummary ConvertToSpecificationSummary(Specification spec, Client client, Service service) =>
            new(spec.Id, spec.Name, client.Id, client.FullName, service.Id, service.Name, spec.DurationMinutes ?? 0, spec.Price, spec.IsOnline, spec.IsWeekendOrHoliday, spec.UsageCount, service.Price);

        // Invoices
        public static BillSummary ConverToBillSumary(BillingDocument? b) => b is null ?
            new BillSummary(null, Guid.NewGuid(), DocumentType.Invoice, 0, string.Empty, new DateTime(), 0, 0) :
            new BillSummary(
                b.Id,
                b.PayerId,
                b.Type,
                b.SequenceNumber,
                b.DocumentNumber,
                b.CreatedUTC,
                b.Tip,
                b.IrpfPercent,
                b.Payer is null ? string.Empty : b.Payer.FullName,
                b.Lines is null ? 0m : b.Lines.Sum(l => l.FinalPrice),
                b.Lines is null ? 0 : b.Lines.Count,
                b.Lines is not null && b.Lines.Count > 0 && b.Lines.All(l => l.IsPaid),
                b.IvaPercent);

        public static BillSummary NewBill() => new(Guid.NewGuid(), Guid.Empty, DocumentType.Invoice, 0, string.Empty, DateTime.Now, 0m, 0m);

        // Sessions
        public static SessionLine ConvertToSessionLine(Session l, Client s) =>
            new(l.Id, l.ClientId, l.Date, l.Name, s.FullName, l.FinalPrice, l.IsPaid, l.DurationMinutes, l.IsLateCancellation);
        public static SessionSummary ConvertToSessionSummary(Session l, string clientName, string documentNumber)
            => new(
                l.Id,
                l.Date,
                l.Name,
                l.FinalPrice,
                l.IsPaid,
                l.ClientId,
                clientName,
                l.BillingDocumentId,
                documentNumber,
                l.DurationMinutes != null,
                l.DurationMinutes ?? 0,
                l.BasePrice,
                l.IsOnline,
                l.TravelAllowance,
                l.IsWeekendOrHoliday,
                l.WeekendFee,
                l.PriceRounding,
                l.Notes,
                l.IsLateCancellation);

        public static SessionSummary NewSession() => new(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Now), string.Empty, 0,
            false, Guid.Empty, string.Empty, null, string.Empty, false, 0, 0, false, 0, false, 0, 0, null);

        public static SessionSummary NewSession(SpecificationSummary s) => new(Guid.NewGuid(), DateOnly.FromDateTime(DateTime.Now), 
            s.ServiceName, 0, false, s.ClientId, s.ClientName, null, string.Empty, s.DurationMinutes > 0, s.DurationMinutes,
            (decimal)(s.Price ?? 0), s.IsOnline, 0, s.IsWeekendOrHoliday, 0, 0, null);

        public static SpecificationSummary NewSpecification() => new(Guid.NewGuid(), string.Empty, Guid.Empty, string.Empty,
            Guid.Empty, string.Empty, 0, null, false, false, 0, 0);

        public static PayerSummary NewPayer() => new(Guid.NewGuid(), string.Empty, string.Empty, 0m, null, null, null, null);

        public static ClientSummary NewClient() => new(Guid.NewGuid(), string.Empty, string.Empty, Guid.Empty, string.Empty);

        public static ServiceSummary NewService() => new(Guid.NewGuid(), string.Empty, true, 0m);
    }

    public interface ISummary
    {
        Guid Id { get; }
        string Name { get; }
    }
}
