using AlekoDispatch.Data;
using AlekoDispatch.Data.Enums;
using AlekoDispatch.Data.Models;
using AlekoDispatch.Services;
using AlekoDispatch.ViewModels.WorkSites;
using Microsoft.EntityFrameworkCore;

namespace AlekoDispatch.Tests.Services
{
    [TestFixture]
    public class WorkSiteServiceTests
    {
        private ApplicationDbContext _context = null!;
        private WorkSiteService _service = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _service = new WorkSiteService(_context);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public async Task GetAllAsync_FiltersBySearchAndStatus_AndAppliesSortOrder()
        {
            await _context.WorkSites.AddRangeAsync(
                new WorkSite
                {
                    Id = 1,
                    Name = "Zebra Highway",
                    Location = "Pleven",
                    Status = WorkSiteStatus.Active,
                    StartDate = new DateTime(2026, 1, 10)
                },
                new WorkSite
                {
                    Id = 2,
                    Name = "Alpha Industrial Park",
                    Location = "Pleven",
                    Status = WorkSiteStatus.Active,
                    StartDate = new DateTime(2026, 3, 5)
                },
                new WorkSite
                {
                    Id = 3,
                    Name = "Alpha Old Quarry",
                    Location = "Yasen",
                    Status = WorkSiteStatus.Completed,
                    StartDate = new DateTime(2025, 5, 1)
                });

            await _context.SaveChangesAsync();

            var activeSortedByName = await _service.GetAllAsync(
                searchTerm: "pleven",
                status: WorkSiteStatus.Active,
                sortOrder: "name_asc");

            var sites = activeSortedByName.WorkSites.ToList();

            Assert.That(sites.Count, Is.EqualTo(2));
            Assert.That(sites[0].Name, Is.EqualTo("Alpha Industrial Park"));
            Assert.That(sites[1].Name, Is.EqualTo("Zebra Highway"));
        }

        [Test]
        public async Task GetDetailsByIdAsync_ReturnsSiteWithAssignedMachinesAndRecentLogs()
        {
            var site = new WorkSite
            {
                Id = 1,
                Name = "Storgozia Excavation",
                Location = "Pleven",
                Description = "Foundation digging",
                Status = WorkSiteStatus.Active,
                StartDate = new DateTime(2026, 2, 1)
            };

            var machine = new HeavyMachine
            {
                Id = 10,
                Model = "CAT 320",
                InventoryNumber = "INV-10",
                IsOperational = true,
                CurrentEngineHours = 250.5,
                CurrentWorkSiteId = 1
            };

            var log = new DailyWorkLog
            {
                Id = 100,
                LogDate = DateTime.Today,
                WorkSiteId = 1,
                HeavyMachineId = 10,
                OperatorName = "Ivan Petrov",
                HoursWorked = 8.0,
                Notes = "Bulk earthmoving"
            };

            await _context.WorkSites.AddAsync(site);
            await _context.HeavyMachines.AddAsync(machine);
            await _context.DailyWorkLogs.AddAsync(log);
            await _context.SaveChangesAsync();

            var details = await _service.GetDetailsByIdAsync(1);
            var missing = await _service.GetDetailsByIdAsync(999);

            Assert.That(missing, Is.Null);
            Assert.That(details, Is.Not.Null);
            Assert.That(details!.Name, Is.EqualTo("Storgozia Excavation"));
            Assert.That(details.AssignedMachines.Count, Is.EqualTo(1));
            Assert.That(details.RecentLogs.Count, Is.EqualTo(1));
            Assert.That(details.RecentLogs.First().WorkerName, Is.EqualTo("Ivan Petrov"));
        }

        [Test]
        public async Task CreateAsync_And_EditAsync_ManageCompletedDateAutomatically()
        {
            await _service.CreateAsync(new WorkSiteFormModel
            {
                Name = "New Road",
                Location = "Pleven",
                StartDate = new DateTime(2026, 4, 1),
                Status = WorkSiteStatus.Completed,
                CompletedDate = null
            });

            var created = await _context.WorkSites.SingleAsync();
            Assert.That(created.CompletedDate, Is.Not.Null);

            var edited = await _service.EditAsync(created.Id, new WorkSiteFormModel
            {
                Id = created.Id,
                Name = "New Road Phase 2",
                Location = "Pleven",
                StartDate = new DateTime(2026, 4, 1),
                Status = WorkSiteStatus.Active,
                CompletedDate = DateTime.Today
            });

            var afterReopen = await _context.WorkSites.FindAsync(created.Id);
            var missingEdit = await _service.EditAsync(404, new WorkSiteFormModel { Name = "X", Location = "Y" });

            Assert.That(edited, Is.True);
            Assert.That(missingEdit, Is.False);
            Assert.That(afterReopen!.Name, Is.EqualTo("New Road Phase 2"));
            Assert.That(afterReopen.CompletedDate, Is.Null);
        }

        [Test]
        public async Task DeleteAsync_ThrowsWhenWorkLogsExist_AndDeletesEmptySite()
        {
            var siteWithLogs = new WorkSite { Id = 1, Name = "Busy Site", Location = "Pleven", Status = WorkSiteStatus.Active };
            var emptySite = new WorkSite { Id = 2, Name = "Empty Site", Location = "Pleven", Status = WorkSiteStatus.Planned };
            var machine = new HeavyMachine { Id = 1, Model = "CAT 320", InventoryNumber = "INV-01", IsOperational = true };
            var log = new DailyWorkLog
            {
                Id = 1,
                LogDate = DateTime.Today,
                WorkSiteId = 1,
                HeavyMachineId = 1,
                OperatorName = "Ivan",
                HoursWorked = 6.0
            };

            await _context.WorkSites.AddRangeAsync(siteWithLogs, emptySite);
            await _context.HeavyMachines.AddAsync(machine);
            await _context.DailyWorkLogs.AddAsync(log);
            await _context.SaveChangesAsync();

            Assert.ThrowsAsync<InvalidOperationException>(async () => await _service.DeleteAsync(1));

            var deletedEmpty = await _service.DeleteAsync(2);
            var deletedMissing = await _service.DeleteAsync(999);

            Assert.That(deletedEmpty, Is.True);
            Assert.That(deletedMissing, Is.False);
            Assert.That(await _context.WorkSites.FindAsync(2), Is.Null);
        }
    }
}