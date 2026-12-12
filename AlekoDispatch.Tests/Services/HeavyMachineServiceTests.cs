using AlekoDispatch.Data;
using AlekoDispatch.Data.Enums;
using AlekoDispatch.Data.Models;
using AlekoDispatch.Services;
using AlekoDispatch.ViewModels.HeavyMachines;
using Microsoft.EntityFrameworkCore;

namespace AlekoDispatch.Tests.Services
{
    [TestFixture]
    public class HeavyMachineServiceTests
    {
        private ApplicationDbContext _context = null!;
        private HeavyMachineService _service = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _service = new HeavyMachineService(_context);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public async Task GetAllAsync_FiltersBySearchTermAndOperationalStatus()
        {
            var site = new WorkSite { Id = 1, Name = "Central Depot", Location = "Pleven", Status = WorkSiteStatus.Active };

            await _context.WorkSites.AddAsync(site);
            await _context.HeavyMachines.AddRangeAsync(
                new HeavyMachine
                {
                    Id = 1,
                    Model = "CAT 320D",
                    InventoryNumber = "ALK-01",
                    IsOperational = true,
                    CurrentWorkSiteId = 1
                },
                new HeavyMachine
                {
                    Id = 2,
                    Model = "Komatsu D65",
                    InventoryNumber = "ALK-02",
                    IsOperational = false,
                    CurrentWorkSiteId = 1
                });

            await _context.SaveChangesAsync();

            var result = await _service.GetAllAsync(searchTerm: "central", isOperational: true);
            var machines = result.Machines.ToList();

            Assert.That(machines.Count, Is.EqualTo(1));
            Assert.That(machines[0].Model, Is.EqualTo("CAT 320D"));
            Assert.That(machines[0].AssignedWorkSiteName, Is.EqualTo("Central Depot"));
        }

        [Test]
        public async Task GetDetailsByIdAsync_CalculatesTotalHoursAndReturnsRecentLogs()
        {
            var site = new WorkSite { Id = 1, Name = "Site A", Location = "Pleven", Status = WorkSiteStatus.Active };
            var machine = new HeavyMachine
            {
                Id = 1,
                Model = "Volvo EC220",
                InventoryNumber = "ALK-05",
                CurrentEngineHours = 520.0,
                IsOperational = true,
                CurrentWorkSiteId = 1
            };

            await _context.WorkSites.AddAsync(site);
            await _context.HeavyMachines.AddAsync(machine);
            await _context.DailyWorkLogs.AddRangeAsync(
                new DailyWorkLog
                {
                    Id = 1,
                    LogDate = DateTime.Today,
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    OperatorName = "Georgi",
                    HoursWorked = 7.5,
                    FuelConsumedLiters = 95.0
                },
                new DailyWorkLog
                {
                    Id = 2,
                    LogDate = DateTime.Today.AddDays(-1),
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    OperatorName = "Georgi",
                    HoursWorked = 8.5,
                    FuelConsumedLiters = 110.0
                });

            await _context.SaveChangesAsync();

            var details = await _service.GetDetailsByIdAsync(1);
            var missing = await _service.GetDetailsByIdAsync(999);

            Assert.That(missing, Is.Null);
            Assert.That(details, Is.Not.Null);
            Assert.That(details!.TotalLogsCount, Is.EqualTo(2));
            Assert.That(details.TotalHoursWorked, Is.EqualTo(16.0));
            Assert.That(details.RecentLogs.Count, Is.EqualTo(2));
        }

        [Test]
        public async Task CreateAsync_And_EditAsync_PersistChangesCorrectly()
        {
            await _service.CreateAsync(new HeavyMachineFormModel
            {
                Model = "JCB 3CX",
                InventoryNumber = "ALK-09",
                Type = default,
                CurrentEngineHours = 120.5,
                IsOperational = true
            });

            var created = await _context.HeavyMachines.SingleAsync();
            Assert.That(created.Model, Is.EqualTo("JCB 3CX"));

            var edited = await _service.EditAsync(created.Id, new HeavyMachineFormModel
            {
                Model = "JCB 3CX Pro",
                InventoryNumber = "ALK-09",
                Type = default,
                CurrentEngineHours = 135.0,
                IsOperational = false
            });

            var updated = await _context.HeavyMachines.FindAsync(created.Id);
            var missingEdit = await _service.EditAsync(404, new HeavyMachineFormModel { Model = "X", InventoryNumber = "Y" });

            Assert.That(edited, Is.True);
            Assert.That(missingEdit, Is.False);
            Assert.That(updated!.Model, Is.EqualTo("JCB 3CX Pro"));
            Assert.That(updated.CurrentEngineHours, Is.EqualTo(135.0));
            Assert.That(updated.IsOperational, Is.False);
        }

        [Test]
        public async Task DeleteAsync_ThrowsWhenLogsExist_AndDeletesUnusedMachine()
        {
            var site = new WorkSite { Id = 1, Name = "Site A", Location = "Pleven", Status = WorkSiteStatus.Active };
            var activeMachine = new HeavyMachine { Id = 1, Model = "Used CAT", InventoryNumber = "ALK-01", IsOperational = true };
            var unusedMachine = new HeavyMachine { Id = 2, Model = "Spare CAT", InventoryNumber = "ALK-02", IsOperational = true };

            await _context.WorkSites.AddAsync(site);
            await _context.HeavyMachines.AddRangeAsync(activeMachine, unusedMachine);
            await _context.DailyWorkLogs.AddAsync(new DailyWorkLog
            {
                Id = 1,
                LogDate = DateTime.Today,
                WorkSiteId = 1,
                HeavyMachineId = 1,
                OperatorName = "Ivan",
                HoursWorked = 5.0
            });
            await _context.SaveChangesAsync();

            Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.DeleteAsync(1));

            var deletedUnused = await _service.DeleteAsync(2);
            var deletedMissing = await _service.DeleteAsync(999);

            Assert.That(deletedUnused, Is.True);
            Assert.That(deletedMissing, Is.False);
            Assert.That(await _context.HeavyMachines.FindAsync(2), Is.Null);
        }
    }
}