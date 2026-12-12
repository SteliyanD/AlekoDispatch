using AlekoDispatch.Data;
using AlekoDispatch.Data.Enums;
using AlekoDispatch.Data.Models;
using AlekoDispatch.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AlekoDispatch.Tests.Services
{
    [TestFixture]
    public class DashboardServiceTests
    {
        private ApplicationDbContext _context = null!;
        private DashboardService _service = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _service = new DashboardService(_context);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public async Task GetDashboardStatsAsync_AggregatesSitesMachinesEmployeesAndTodaysLogs()
        {
            await _context.Users.AddRangeAsync(
                new IdentityUser { Id = "u1", Email = "a@aleko.bg" },
                new IdentityUser { Id = "u2", Email = "b@aleko.bg" });

            await _context.WorkSites.AddRangeAsync(
                new WorkSite { Id = 1, Name = "Active Site", Location = "Pleven", Status = WorkSiteStatus.Active },
                new WorkSite { Id = 2, Name = "Completed Site", Location = "Yasen", Status = WorkSiteStatus.Completed });

            await _context.HeavyMachines.AddRangeAsync(
                new HeavyMachine { Id = 1, Model = "CAT 320", InventoryNumber = "INV-01", IsOperational = true },
                new HeavyMachine { Id = 2, Model = "CAT 330", InventoryNumber = "INV-02", IsOperational = true },
                new HeavyMachine { Id = 3, Model = "Broken Volvo", InventoryNumber = "INV-03", IsOperational = false });

            await _context.DailyWorkLogs.AddRangeAsync(
                new DailyWorkLog
                {
                    Id = 1,
                    LogDate = DateTime.Today,
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    OperatorName = "Ivan",
                    HoursWorked = 8.0,
                    FuelConsumedLiters = 110.5
                },
                new DailyWorkLog
                {
                    Id = 2,
                    LogDate = DateTime.Today,
                    WorkSiteId = 1,
                    HeavyMachineId = 2,
                    OperatorName = "Georgi",
                    HoursWorked = 7.0,
                    FuelConsumedLiters = 89.5
                },
                new DailyWorkLog
                {
                    Id = 3,
                    LogDate = DateTime.Today.AddDays(-2),
                    WorkSiteId = 2,
                    HeavyMachineId = 1,
                    OperatorName = "Ivan",
                    HoursWorked = 6.0,
                    FuelConsumedLiters = 75.0
                });

            await _context.SaveChangesAsync();

            var stats = await _service.GetDashboardStatsAsync();

            Assert.That(stats.TotalWorkSites, Is.EqualTo(2));
            Assert.That(stats.ActiveWorkSites, Is.EqualTo(1));
            Assert.That(stats.TotalMachines, Is.EqualTo(3));
            Assert.That(stats.OperationalMachines, Is.EqualTo(2));
            Assert.That(stats.MaintenanceMachines, Is.EqualTo(1));
            Assert.That(stats.TotalEmployees, Is.EqualTo(2));
            Assert.That(stats.LogsSubmittedToday, Is.EqualTo(2));
            Assert.That(stats.FuelConsumedTodayLiters, Is.EqualTo(200.0));
            Assert.That(stats.RecentLogs.Count(), Is.EqualTo(3));
            Assert.That(stats.RecentLogs.First().Id, Is.EqualTo(2));
        }
    }
}