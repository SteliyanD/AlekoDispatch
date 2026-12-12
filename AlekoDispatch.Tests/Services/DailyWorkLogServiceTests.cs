using AlekoDispatch.Data;
using AlekoDispatch.Data.Enums;
using AlekoDispatch.Data.Models;
using AlekoDispatch.Services;
using AlekoDispatch.ViewModels.DailyWorkLogs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AlekoDispatch.Tests.Services
{
    [TestFixture]
    public class DailyWorkLogServiceTests
    {
        private ApplicationDbContext _context = null!;
        private DailyWorkLogService _service = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _service = new DailyWorkLogService(_context);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public async Task CreateAsync_LinksActiveEmployeeProfile_UpdatesMachineHoursAndSite()
        {
            var user = new IdentityUser { Id = "op-1", Email = "operator@aleko.bg" };
            var profile = new EmployeeProfile
            {
                Id = 10,
                UserId = "op-1",
                User = user,
                FullName = "Marin Georgiev",
                Position = "Excavator Operator",
                HourlyRate = 22m,
                HireDate = new DateTime(2025, 6, 1),
                IsActive = true
            };
            var site = new WorkSite { Id = 1, Name = "Industrial Zone", Location = "Pleven", Status = WorkSiteStatus.Active };
            var machine = new HeavyMachine
            {
                Id = 1,
                Model = "CAT 330",
                InventoryNumber = "CAT-330-01",
                IsOperational = true,
                CurrentEngineHours = 100.0
            };

            await _context.Users.AddAsync(user);
            await _context.EmployeeProfiles.AddAsync(profile);
            await _context.WorkSites.AddAsync(site);
            await _context.HeavyMachines.AddAsync(machine);
            await _context.SaveChangesAsync();

            var form = new DailyWorkLogFormModel
            {
                LogDate = DateTime.Today,
                WorkSiteId = 1,
                HeavyMachineId = 1,
                HoursWorked = 8.5,
                FuelConsumedLiters = 120.0,
                DebrisHauledTons = 45.0,
                OperatorName = "Ignored Form Name",
                Notes = "   "
            };

            await _service.CreateAsync(form, "op-1", "fallback@aleko.bg");

            var savedLog = await _context.DailyWorkLogs.SingleAsync();
            var updatedMachine = await _context.HeavyMachines.FindAsync(1);

            Assert.That(savedLog.EmployeeProfileId, Is.EqualTo(10));
            Assert.That(savedLog.OperatorName, Is.EqualTo("Marin Georgiev"));
            Assert.That(savedLog.Notes, Is.Null);
            Assert.That(updatedMachine!.CurrentEngineHours, Is.EqualTo(108.5));
            Assert.That(updatedMachine.CurrentWorkSiteId, Is.EqualTo(1));
        }

        [Test]
        public async Task CreateAsync_ThrowsInvalidOperationException_WhenEmployeeIsInactive()
        {
            var user = new IdentityUser { Id = "op-inactive", Email = "inactive@aleko.bg" };
            var profile = new EmployeeProfile
            {
                Id = 11,
                UserId = "op-inactive",
                User = user,
                FullName = "Inactive Operator",
                Position = "Operator",
                HourlyRate = 20m,
                HireDate = new DateTime(2025, 1, 1),
                IsActive = false
            };
            var site = new WorkSite { Id = 1, Name = "Site A", Location = "Pleven", Status = WorkSiteStatus.Active };
            var machine = new HeavyMachine { Id = 1, Model = "CAT 320", InventoryNumber = "INV-01", IsOperational = true };

            await _context.Users.AddAsync(user);
            await _context.EmployeeProfiles.AddAsync(profile);
            await _context.WorkSites.AddAsync(site);
            await _context.HeavyMachines.AddAsync(machine);
            await _context.SaveChangesAsync();

            var form = new DailyWorkLogFormModel
            {
                LogDate = DateTime.Today,
                WorkSiteId = 1,
                HeavyMachineId = 1,
                HoursWorked = 8.0
            };

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await _service.CreateAsync(form, "op-inactive"));
        }

        [Test]
        public async Task CreateAsync_ThrowsInvalidOperationException_WhenMachineIsNotOperationalOrSiteInactive()
        {
            var brokenMachine = new HeavyMachine { Id = 1, Model = "Broken CAT", InventoryNumber = "INV-99", IsOperational = false };
            var workingMachine = new HeavyMachine { Id = 2, Model = "Working CAT", InventoryNumber = "INV-02", IsOperational = true };
            var activeSite = new WorkSite { Id = 1, Name = "Active Site", Location = "Pleven", Status = WorkSiteStatus.Active };
            var closedSite = new WorkSite { Id = 2, Name = "Closed Site", Location = "Pleven", Status = WorkSiteStatus.Completed };

            await _context.HeavyMachines.AddRangeAsync(brokenMachine, workingMachine);
            await _context.WorkSites.AddRangeAsync(activeSite, closedSite);
            await _context.SaveChangesAsync();

            var brokenMachineForm = new DailyWorkLogFormModel
            {
                LogDate = DateTime.Today,
                WorkSiteId = 1,
                HeavyMachineId = 1,
                HoursWorked = 5.0
            };

            var closedSiteForm = new DailyWorkLogFormModel
            {
                LogDate = DateTime.Today,
                WorkSiteId = 2,
                HeavyMachineId = 2,
                HoursWorked = 5.0
            };

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await _service.CreateAsync(brokenMachineForm, "admin-no-profile", "Admin"));

            Assert.ThrowsAsync<InvalidOperationException>(async () =>
                await _service.CreateAsync(closedSiteForm, "admin-no-profile", "Admin"));
        }

        [Test]
        public async Task DeleteAsync_RemovesLogAndSubtractsEngineHours_AndThrowsIfHoursWouldGoNegative()
        {
            var site = new WorkSite { Id = 1, Name = "Site A", Location = "Pleven", Status = WorkSiteStatus.Active };
            var machine = new HeavyMachine
            {
                Id = 1,
                Model = "CAT 320",
                InventoryNumber = "INV-01",
                IsOperational = true,
                CurrentEngineHours = 50.0
            };

            var validLog = new DailyWorkLog
            {
                Id = 1,
                LogDate = DateTime.Today,
                WorkSiteId = 1,
                HeavyMachineId = 1,
                OperatorName = "Ivan",
                HoursWorked = 10.0
            };

            var corruptLog = new DailyWorkLog
            {
                Id = 2,
                LogDate = DateTime.Today,
                WorkSiteId = 1,
                HeavyMachineId = 1,
                OperatorName = "Ivan",
                HoursWorked = 60.0
            };

            await _context.WorkSites.AddAsync(site);
            await _context.HeavyMachines.AddAsync(machine);
            await _context.DailyWorkLogs.AddRangeAsync(validLog, corruptLog);
            await _context.SaveChangesAsync();

            var deleted = await _service.DeleteAsync(1);
            var machineAfterDelete = await _context.HeavyMachines.FindAsync(1);

            Assert.That(deleted, Is.True);
            Assert.That(machineAfterDelete!.CurrentEngineHours, Is.EqualTo(40.0));
            Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.DeleteAsync(2));
        }
    }
}