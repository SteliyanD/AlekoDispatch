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
                Status = EmployeeAccountStatus.Active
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
                Status = EmployeeAccountStatus.Deactivated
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
        public async Task GetAllAsync_FiltersBySiteMachineSearchTerm_AndPaginates()
        {
            var site1 = new WorkSite { Id = 1, Name = "West Demolition", Location = "Pleven", Status = WorkSiteStatus.Active };
            var site2 = new WorkSite { Id = 2, Name = "East Excavation", Location = "Yasen", Status = WorkSiteStatus.Active };
            var cat = new HeavyMachine { Id = 1, Model = "CAT 320 GC", InventoryNumber = "EH-104", IsOperational = true };
            var jcb = new HeavyMachine { Id = 2, Model = "JCB 4CX", InventoryNumber = "EH-201", IsOperational = true };

            await _context.WorkSites.AddRangeAsync(site1, site2);
            await _context.HeavyMachines.AddRangeAsync(cat, jcb);

            await _context.DailyWorkLogs.AddRangeAsync(
                new DailyWorkLog
                {
                    Id = 1,
                    LogDate = new DateTime(2026, 11, 10),
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    OperatorName = "Georgi Petrov",
                    HoursWorked = 8.0,
                    Notes = "Foundation digging"
                },
                new DailyWorkLog
                {
                    Id = 2,
                    LogDate = new DateTime(2026, 11, 11),
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    OperatorName = "Georgi Petrov",
                    HoursWorked = 7.5,
                    Notes = "Foundation trenching"
                },
                new DailyWorkLog
                {
                    Id = 3,
                    LogDate = new DateTime(2026, 11, 12),
                    WorkSiteId = 2,
                    HeavyMachineId = 2,
                    OperatorName = "Ivan Dimitrov",
                    HoursWorked = 6.0,
                    Notes = "Site grading"
                });

            await _context.SaveChangesAsync();

            var filteredPage1 = await _service.GetAllAsync(
                workSiteId: 1,
                heavyMachineId: 1,
                searchTerm: "foundation",
                currentPage: 1,
                pageSize: 1);

            var filteredPage2 = await _service.GetAllAsync(
                workSiteId: 1,
                heavyMachineId: 1,
                searchTerm: "foundation",
                currentPage: 2,
                pageSize: 1);

            Assert.That(filteredPage1.TotalLogs, Is.EqualTo(2));
            Assert.That(filteredPage1.TotalPages, Is.EqualTo(2));
            Assert.That(filteredPage1.CurrentPage, Is.EqualTo(1));
            Assert.That(filteredPage1.Logs.Count(), Is.EqualTo(1));
            Assert.That(filteredPage1.Logs.First().Notes, Is.EqualTo("Foundation trenching"));

            Assert.That(filteredPage2.CurrentPage, Is.EqualTo(2));
            Assert.That(filteredPage2.Logs.First().Notes, Is.EqualTo("Foundation digging"));
        }

        [Test]
        public async Task SelectListHelpers_ReturnOnlyActiveSitesAndOperationalMachines()
        {
            await _context.WorkSites.AddRangeAsync(
                new WorkSite { Id = 1, Name = "Active Site", Location = "Pleven", Status = WorkSiteStatus.Active },
                new WorkSite { Id = 2, Name = "Planned Site", Location = "Pleven", Status = WorkSiteStatus.Planned },
                new WorkSite { Id = 3, Name = "Completed Site", Location = "Pleven", Status = WorkSiteStatus.Completed });

            await _context.HeavyMachines.AddRangeAsync(
                new HeavyMachine { Id = 1, Model = "Working CAT", InventoryNumber = "EH-01", IsOperational = true },
                new HeavyMachine { Id = 2, Model = "Broken Volvo", InventoryNumber = "EH-02", IsOperational = false });

            await _context.SaveChangesAsync();

            var activeSites = (await _service.GetActiveWorkSitesSelectListAsync()).ToList();
            var operationalMachines = (await _service.GetOperationalMachinesSelectListAsync()).ToList();
            var allSites = (await _service.GetWorkSitesSelectListAsync()).ToList();
            var allMachines = (await _service.GetAllMachinesSelectListAsync()).ToList();
            var newForm = _service.GetNewLogFormModelAsync();

            Assert.That(activeSites.Count, Is.EqualTo(1));
            Assert.That(activeSites[0].Text, Is.EqualTo("Active Site (Pleven)"));
            Assert.That(operationalMachines.Count, Is.EqualTo(1));
            Assert.That(operationalMachines[0].Text, Does.Contain("Working CAT"));
            Assert.That(allSites.Count, Is.EqualTo(3));
            Assert.That(allMachines.Count, Is.EqualTo(2));
            Assert.That(newForm, Is.Not.Null);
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