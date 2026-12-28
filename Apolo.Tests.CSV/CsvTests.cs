using CSV;
using Models;
using FluentAssertions;

namespace Apolo.Tests.CSV
{
    [TestClass]
    public class CsvTests
    {
        [TestMethod]
        public async Task ReadWrite_NonArchive_RoundtripsProperly()
        {
            var dummy = new DummyData();
            var data = (
                dummy.Services,
                dummy.Payers,
                dummy.Students,
                dummy.Specifications,
                dummy.Lessons,
                dummy.Bills
            );

            var tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempPath);

            var writer = new Writer();
            writer.WriteCSV(tempPath, in data, archive: false);
            
            // Writer creates a subdirectory starting with "Apolo_Export_"
            var subdirectories = Directory.GetDirectories(tempPath, "Apolo_Export_*");
            Assert.HasCount(1, subdirectories, "Export directory was not created.");
            var exportFolder = subdirectories[0];

            var reader = new Reader();
            await reader.ReadCSV(exportFolder, false);

            foreach (var lesson in dummy.Lessons) 
                lesson.Notes ??= string.Empty;

            reader.Services.Should().BeEquivalentTo(dummy.Services);
            reader.Payers.Should().BeEquivalentTo(dummy.Payers);
            reader.Students.Should().BeEquivalentTo(dummy.Students);
            reader.Specifications.Should().BeEquivalentTo(dummy.Specifications);
            reader.Lessons.Should().BeEquivalentTo(dummy.Lessons);
            reader.Bills.Should().BeEquivalentTo(dummy.Bills);

            Directory.Delete(tempPath, true);
        }

        [TestMethod]
        public async Task ReadWrite_Archive_RoundtripsProperly()
        {
            var dummy = new DummyData();
            var data = (
                new List<Service>(), 
                dummy.ArchivePayers,
                dummy.ArchiveStudents,
                new List<Specification>(),
                dummy.ArchiveLessons,
                dummy.ArchiveBills
            );

            var tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempPath);

            var writer = new Writer();
            writer.WriteCSV(tempPath, in data, archive: true);
            
            // Writer creates a subdirectory starting with "Apolo_Archive_"
            var subdirectories = Directory.GetDirectories(tempPath, "Apolo_Archive_*");
            Assert.HasCount(1, subdirectories, "Archive directory was not created.");
            var exportFolder = subdirectories[0];

            var reader = new Reader();
            await reader.ReadCSV(exportFolder, true);

            foreach (var lesson in dummy.ArchiveLessons)
                lesson.Notes ??= string.Empty;

            reader.Services.Should().BeEmpty();
            reader.Payers.Should().BeEquivalentTo(dummy.ArchivePayers);
            reader.Students.Should().BeEquivalentTo(dummy.ArchiveStudents);
            reader.Specifications.Should().BeEmpty();
            reader.Lessons.Should().BeEquivalentTo(dummy.ArchiveLessons);
            reader.Bills.Should().BeEquivalentTo(dummy.ArchiveBills);

            Directory.Delete(tempPath, true);
        }

        [TestMethod]
        public async Task Read_OldCsvWithIsPricePerHour_BackwardCompatible()
        {
            var tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempPath);

            // Create minimal required files for archive read
            await File.WriteAllTextAsync(Path.Combine(tempPath, "Services.csv"), "Id,Name,Price,IsPricePerHour\n");
            await File.WriteAllTextAsync(Path.Combine(tempPath, "Payers.csv"), "Id,FirstName,LastName,Address,ZipCode,City,TaxId\n");
            await File.WriteAllTextAsync(Path.Combine(tempPath, "Students.csv"), "Id,FirstName,LastName,PayerId\n");
            await File.WriteAllTextAsync(Path.Combine(tempPath, "Bills.csv"), "Id,DocumentNumber,Type,CreatedUTC,PayerId,SequenceNumber\n");

            var studentId = Guid.NewGuid();
            var lesson1Id = Guid.NewGuid();
            var lesson2Id = Guid.NewGuid();

            // Older CSV header containing IsPricePerHour
            var lessonsCsvContent =
                "Id,Date,Name,StudentName,FinalPrice,IsPaid,Notes,BillName,IsPricePerHour,DurationMinutes,BasePrice,IsOnline,TravelAllowance,IsWeekendOrHoliday,WeekendFee,Tip,StudentId,BillId\n" +
                $"{lesson1Id},10-06-2024,Lesson Per Hour,,40.00,True,,,True,60,40.00,True,0,False,0,0,{studentId},\n" +
                $"{lesson2Id},11-06-2024,Lesson Flat Rate,,50.00,True,,,False,60,50.00,True,0,False,0,0,{studentId},\n";

            await File.WriteAllTextAsync(Path.Combine(tempPath, "Lessons.csv"), lessonsCsvContent);

            var reader = new Reader();
            await reader.ReadCSV(tempPath, isArchive: true);

            reader.Lessons.Should().HaveCount(2);

            var lesson1 = reader.Lessons.First(l => l.Id == lesson1Id);
            lesson1.DurationMinutes.Should().Be(60);

            var lesson2 = reader.Lessons.First(l => l.Id == lesson2Id);
            lesson2.DurationMinutes.Should().BeNull();

            Directory.Delete(tempPath, true);
        }

        [TestMethod]
        public async Task Read_OldCsvWithLessonTips_MigratedToBillingDocumentsAndUnattachedTipsRemoved()
        {
            var tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tempPath);

            var billId = Guid.NewGuid();
            var payerId = Guid.NewGuid();
            var studentId = Guid.NewGuid();
            var lesson1Id = Guid.NewGuid();
            var lesson2Id = Guid.NewGuid();
            var lessonNoBillId = Guid.NewGuid();

            // Minimal required CSVs
            await File.WriteAllTextAsync(Path.Combine(tempPath, "Services.csv"), "Id,Name,Price,IsPricePerHour\n");
            await File.WriteAllTextAsync(Path.Combine(tempPath, "Payers.csv"), $"Id,FirstName,LastName,Address,ZipCode,City,TaxId\n{payerId},Test,Payer,,,,\n");
            await File.WriteAllTextAsync(Path.Combine(tempPath, "Students.csv"), $"Id,FirstName,LastName,PayerId\n{studentId},Test,Student,{payerId}\n");
            // Older Bills CSV without Tip or IrpfPercent
            await File.WriteAllTextAsync(Path.Combine(tempPath, "Bills.csv"),
                "Id,DocumentNumber,Type,CreatedUTC,PayerId,SequenceNumber\n" +
                $"{billId},06-2024-1,Invoice,30-06-2024 00:00:00,{payerId},1\n");

            // Older Lessons CSV with Tips: lesson 1 has 5.50 tip, lesson 2 has 4.50 tip (both on billId), lesson 3 has 10 tip (no bill)
            var lessonsCsvContent =
                "Id,Date,Name,StudentName,FinalPrice,IsPaid,Notes,BillName,IsPricePerHour,DurationMinutes,BasePrice,IsOnline,TravelAllowance,IsWeekendOrHoliday,WeekendFee,Tip,StudentId,BillId\n" +
                $"{lesson1Id},10-06-2024,Lesson 1,,40.00,True,,,True,60,40.00,True,0,False,0,5.50,{studentId},{billId}\n" +
                $"{lesson2Id},11-06-2024,Lesson 2,,50.00,True,,,True,60,50.00,True,0,False,0,4.50,{studentId},{billId}\n" +
                $"{lessonNoBillId},12-06-2024,Lesson Unbilled,,30.00,False,,,True,60,30.00,True,0,False,0,10.00,{studentId},\n";

            await File.WriteAllTextAsync(Path.Combine(tempPath, "Lessons.csv"), lessonsCsvContent);

            var reader = new Reader();
            await reader.ReadCSV(tempPath, isArchive: true);

            reader.Bills.Should().HaveCount(1);
            var bill = reader.Bills.First();
            // Tips from lesson 1 (5.50) and lesson 2 (4.50) aggregated to 10.00
            bill.Tip.Should().Be(10.00m);

            reader.Lessons.Should().HaveCount(3);
            var unbilledLesson = reader.Lessons.First(l => l.Id == lessonNoBillId);
            unbilledLesson.BillingDocumentId.Should().BeNull();

            Directory.Delete(tempPath, true);
        }
    }
}
