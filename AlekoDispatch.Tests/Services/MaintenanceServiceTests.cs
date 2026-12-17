using AlekoDispatch.Data;
using AlekoDispatch.Data.Models;
using AlekoDispatch.Services;
using AlekoDispatch.ViewModels.Maintenance;
using Microsoft.EntityFrameworkCore;

namespace AlekoDispatch.Tests.Services
{
    [TestFixture]
    public class MaintenanceServiceTests
    {
        private ApplicationDbContext _context = null!;
        private MaintenanceService _service = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _service = new MaintenanceService(_context);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public async Task GetAllAsync_FiltersByMachineAndSearchTerm_AndCalculatesTotalCost()
        {
            var cat = new HeavyMachine { Id = 1, Model = "CAT 320 GC", InventoryNumber = "EH-104", IsOperational = true };
            var volvo = new HeavyMachine { Id = 2, Model = "Volvo EC250E", InventoryNumber = "EH-109", IsOperational = false };

            await _context.HeavyMachines.AddRangeAsync(cat, volvo);
            await _context.MaintenanceRecords.AddRangeAsync(
                new MaintenanceRecord
                {
                    Id = 1,
                    HeavyMachineId = 1,
                    MaintenanceDate = new DateTime(2026, 10, 20),
                    Description = "500-hour oil and hydraulic filter change",
                    Cost = 650.00m,
                    EngineHoursAtService = 3400.0,
                    PerformedBy = "Aleko Workshop"
                },
                new MaintenanceRecord
                {
                    Id = 2,
                    HeavyMachineId = 1,
                    MaintenanceDate = new DateTime(2026, 11, 5),
                    Description = "Track tensioner inspection",
                    Cost = 180.00m,
                    EngineHoursAtService = 3450.0,
                    PerformedBy = "Ivan Petrov"
                },
                new MaintenanceRecord
                {
                    Id = 3,
                    HeavyMachineId = 2,
                    MaintenanceDate = new DateTime(2026, 11, 10),
                    Description = "Hydraulic cylinder seal overhaul",
                    Cost = 1450.00m,
                    EngineHoursAtService = 7410.0,
                    PerformedBy = "HydroTech Pleven"
                });

            await _context.SaveChangesAsync();

            var result = await _service.GetAllAsync(heavyMachineId: 1, searchTerm: "hydraulic");

            Assert.That(result.TotalRecords, Is.EqualTo(1));
            Assert.That(result.TotalCost, Is.EqualTo(650.00m));
            Assert.That(result.Records.Count, Is.EqualTo(1));
            Assert.That(result.Records[0].MachineInventoryNumber, Is.EqualTo("EH-104"));
            Assert.That(result.Machines.Count(), Is.EqualTo(2));
        }

        [Test]
        public async Task GetAllAsync_PaginatesResultsAndClampsOutOfRangePages()
        {
            var machine = new HeavyMachine { Id = 1, Model = "JCB 4CX", InventoryNumber = "EH-201", IsOperational = true };
            await _context.HeavyMachines.AddAsync(machine);

            for (int i = 1; i <= 5; i++)
            {
                await _context.MaintenanceRecords.AddAsync(new MaintenanceRecord
                {
                    Id = i,
                    HeavyMachineId = 1,
                    MaintenanceDate = new DateTime(2026, 11, i),
                    Description = $"Service check #{i}",
                    Cost = 100m * i,
                    EngineHoursAtService = 2000 + i,
                    PerformedBy = "Aleko Workshop"
                });
            }

            await _context.SaveChangesAsync();

            var page2 = await _service.GetAllAsync(heavyMachineId: null, searchTerm: null, currentPage: 2, pageSize: 2);
            var clampedHigh = await _service.GetAllAsync(heavyMachineId: null, searchTerm: null, currentPage: 99, pageSize: 2);
            var clampedLow = await _service.GetAllAsync(heavyMachineId: null, searchTerm: null, currentPage: -3, pageSize: 0);

            Assert.That(page2.TotalRecords, Is.EqualTo(5));
            Assert.That(page2.TotalPages, Is.EqualTo(3));
            Assert.That(page2.CurrentPage, Is.EqualTo(2));
            Assert.That(page2.Records.Count, Is.EqualTo(2));
            Assert.That(page2.Records[0].Description, Is.EqualTo("Service check #3"));

            Assert.That(clampedHigh.CurrentPage, Is.EqualTo(3));
            Assert.That(clampedHigh.Records.Count, Is.EqualTo(1));
            Assert.That(clampedLow.CurrentPage, Is.EqualTo(1));
            Assert.That(clampedLow.PageSize, Is.EqualTo(10));
        }

        [Test]
        public async Task GetCreateFormAsync_ReturnsPrefilledModelForValidMachine_EmptyWithListWhenNull_AndNullWhenMissing()
        {
            await _context.HeavyMachines.AddAsync(new HeavyMachine
            {
                Id = 1,
                Model = "Komatsu PC210LC",
                InventoryNumber = "EH-105",
                CurrentEngineHours = 5120.5,
                IsOperational = true
            });
            await _context.SaveChangesAsync();

            var validForm = await _service.GetCreateFormAsync(1);
            var generalForm = await _service.GetCreateFormAsync(null);
            var missingForm = await _service.GetCreateFormAsync(404);

            Assert.That(missingForm, Is.Null);

            Assert.That(validForm, Is.Not.Null);
            Assert.That(validForm!.HeavyMachineId, Is.EqualTo(1));
            Assert.That(validForm.MachineDisplayName, Is.EqualTo("Komatsu PC210LC [EH-105]"));
            Assert.That(validForm.EngineHoursAtService, Is.EqualTo(5120.5));
            Assert.That(validForm.Machines.Count(), Is.EqualTo(1));

            Assert.That(generalForm, Is.Not.Null);
            Assert.That(generalForm!.HeavyMachineId, Is.EqualTo(0));
            Assert.That(generalForm.MachineDisplayName, Is.Null);
            Assert.That(generalForm.Machines.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task CreateAsync_PersistsRecordWhenMachineExists_AndReturnsFalseWhenMissing()
        {
            await _context.HeavyMachines.AddAsync(new HeavyMachine
            {
                Id = 1,
                Model = "CAT 320 GC",
                InventoryNumber = "EH-104",
                IsOperational = true
            });
            await _context.SaveChangesAsync();

            var missingResult = await _service.CreateAsync(new MaintenanceRecordFormModel
            {
                HeavyMachineId = 999,
                MaintenanceDate = DateTime.Today,
                Description = "Oil change",
                Cost = 200m,
                EngineHoursAtService = 100,
                PerformedBy = "Mechanic"
            });

            var validResult = await _service.CreateAsync(new MaintenanceRecordFormModel
            {
                HeavyMachineId = 1,
                MaintenanceDate = new DateTime(2026, 12, 1),
                Description = "  Hydraulic hose replacement  ",
                Cost = 340.50m,
                EngineHoursAtService = 3500.0,
                PerformedBy = "  Aleko Service  "
            });

            var saved = await _context.MaintenanceRecords.SingleAsync();

            Assert.That(missingResult, Is.False);
            Assert.That(validResult, Is.True);
            Assert.That(saved.Description, Is.EqualTo("Hydraulic hose replacement"));
            Assert.That(saved.PerformedBy, Is.EqualTo("Aleko Service"));
            Assert.That(saved.Cost, Is.EqualTo(340.50m));
        }

        [Test]
        public async Task DeleteAsync_RemovesRecordAndReturnsMachineId_OrNullWhenMissing()
        {
            await _context.HeavyMachines.AddAsync(new HeavyMachine
            {
                Id = 7,
                Model = "CAT 320 GC",
                InventoryNumber = "EH-104",
                IsOperational = true
            });
            await _context.MaintenanceRecords.AddAsync(new MaintenanceRecord
            {
                Id = 12,
                HeavyMachineId = 7,
                MaintenanceDate = DateTime.Today,
                Description = "Filter replacement",
                Cost = 150m,
                EngineHoursAtService = 3450,
                PerformedBy = "Workshop"
            });
            await _context.SaveChangesAsync();

            var missingDelete = await _service.DeleteAsync(999);
            var validDelete = await _service.DeleteAsync(12);

            Assert.That(missingDelete, Is.Null);
            Assert.That(validDelete, Is.EqualTo(7));
            Assert.That(await _context.MaintenanceRecords.FindAsync(12), Is.Null);
        }
    }
}