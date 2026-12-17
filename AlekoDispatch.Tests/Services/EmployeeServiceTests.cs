using AlekoDispatch.Data;
using AlekoDispatch.Data.Enums;
using AlekoDispatch.Data.Models;
using AlekoDispatch.Services;
using AlekoDispatch.ViewModels.Employees;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AlekoDispatch.Tests.Services
{
    [TestFixture]
    public class EmployeeServiceTests
    {
        private ApplicationDbContext _context = null!;
        private EmployeeService _service = null!;

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);
            _service = new EmployeeService(_context);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public async Task GetProfileByUserIdAsync_ReturnsProfileWithCalculatedTotals()
        {
            var user = new IdentityUser { Id = "user-1", Email = "ivan@aleko.bg", UserName = "ivan@aleko.bg" };
            var site = new WorkSite { Id = 1, Name = "Site A", Location = "Pleven", Status = WorkSiteStatus.Active };
            var machine = new HeavyMachine { Id = 1, Model = "CAT 320", InventoryNumber = "INV-01", IsOperational = true };

            var profile = new EmployeeProfile
            {
                Id = 1,
                UserId = user.Id,
                User = user,
                FullName = "Ivan Petrov",
                Position = "Excavator Operator",
                PhoneNumber = "0888123456",
                HourlyRate = 20m,
                HireDate = new DateTime(2025, 5, 1),
                Status = EmployeeAccountStatus.Active
            };

            await _context.Users.AddAsync(user);
            await _context.WorkSites.AddAsync(site);
            await _context.HeavyMachines.AddAsync(machine);
            await _context.EmployeeProfiles.AddAsync(profile);

            await _context.DailyWorkLogs.AddRangeAsync(
                new DailyWorkLog
                {
                    Id = 1,
                    LogDate = DateTime.Today,
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    EmployeeProfileId = 1,
                    OperatorName = "Ivan Petrov",
                    HoursWorked = 8.0
                },
                new DailyWorkLog
                {
                    Id = 2,
                    LogDate = DateTime.Today.AddDays(-1),
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    EmployeeProfileId = 1,
                    OperatorName = "Ivan Petrov",
                    HoursWorked = 4.5
                });

            await _context.SaveChangesAsync();

            var result = await _service.GetProfileByUserIdAsync("user-1");

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.FullName, Is.EqualTo("Ivan Petrov"));
            Assert.That(result.Email, Is.EqualTo("ivan@aleko.bg"));
            Assert.That(result.TotalHoursWorked, Is.EqualTo(12.5m));
            Assert.That(result.TotalEarnings, Is.EqualTo(250.0m));
        }

        [Test]
        public async Task GetProfileByUserIdAsync_ReturnsNull_WhenUserDoesNotExist()
        {
            var result = await _service.GetProfileByUserIdAsync("missing-user");

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetMyHoursAsync_DefaultsToCurrentMonth_AndReturnsAllWhenShowAllTimeIsTrue()
        {
            var user = new IdentityUser { Id = "user-1", Email = "ivan@aleko.bg" };
            var site1 = new WorkSite { Id = 1, Name = "Site A", Location = "Pleven", Status = WorkSiteStatus.Active };
            var site2 = new WorkSite { Id = 2, Name = "Site B", Location = "Yasen", Status = WorkSiteStatus.Active };
            var machine = new HeavyMachine { Id = 1, Model = "Volvo EC220", InventoryNumber = "INV-02", IsOperational = true };

            var profile = new EmployeeProfile
            {
                Id = 1,
                UserId = "user-1",
                User = user,
                FullName = "Ivan Petrov",
                Position = "Operator",
                HourlyRate = 15m,
                HireDate = new DateTime(2025, 1, 10),
                Status = EmployeeAccountStatus.Active
            };

            var thisMonthDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var previousMonthDate = thisMonthDate.AddMonths(-1);

            await _context.Users.AddAsync(user);
            await _context.WorkSites.AddRangeAsync(site1, site2);
            await _context.HeavyMachines.AddAsync(machine);
            await _context.EmployeeProfiles.AddAsync(profile);

            await _context.DailyWorkLogs.AddRangeAsync(
                new DailyWorkLog
                {
                    Id = 1,
                    LogDate = thisMonthDate,
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    EmployeeProfileId = 1,
                    OperatorName = "Ivan Petrov",
                    HoursWorked = 8.0
                },
                new DailyWorkLog
                {
                    Id = 2,
                    LogDate = previousMonthDate,
                    WorkSiteId = 2,
                    HeavyMachineId = 1,
                    EmployeeProfileId = 1,
                    OperatorName = "Ivan Petrov",
                    HoursWorked = 10.0
                });

            await _context.SaveChangesAsync();

            var defaultResult = await _service.GetMyHoursAsync("user-1");
            var allTimeResult = await _service.GetMyHoursAsync("user-1", showAllTime: true);
            var siteFilteredResult = await _service.GetMyHoursAsync("user-1", workSiteId: 2, showAllTime: true);

            Assert.That(defaultResult, Is.Not.Null);
            Assert.That(defaultResult!.WorkLogs.Count(), Is.EqualTo(1));
            Assert.That(defaultResult.FilteredHoursWorked, Is.EqualTo(8.0m));
            Assert.That(defaultResult.FilteredEarnings, Is.EqualTo(120.0m));

            Assert.That(allTimeResult!.WorkLogs.Count(), Is.EqualTo(2));
            Assert.That(allTimeResult.FilteredHoursWorked, Is.EqualTo(18.0m));
            Assert.That(allTimeResult.FilteredEarnings, Is.EqualTo(270.0m));

            Assert.That(siteFilteredResult!.WorkLogs.Count(), Is.EqualTo(1));
            Assert.That(siteFilteredResult.FilteredHoursWorked, Is.EqualTo(10.0m));
        }

        [Test]
        public async Task GetAllAdminAsync_FiltersByStatusAndSearch_AndComputesMonthlyVsAllTime()
        {
            var user1 = new IdentityUser { Id = "u1", Email = "georgi@aleko.bg" };
            var user2 = new IdentityUser { Id = "u2", Email = "petar@aleko.bg" };
            var site = new WorkSite { Id = 1, Name = "Site A", Location = "Pleven", Status = WorkSiteStatus.Active };
            var machine = new HeavyMachine { Id = 1, Model = "CAT 320", InventoryNumber = "INV-01", IsOperational = true };

            var activeEmp = new EmployeeProfile
            {
                Id = 1,
                UserId = "u1",
                User = user1,
                FullName = "Georgi Dimitrov",
                Position = "Bulldozer Operator",
                HourlyRate = 25m,
                HireDate = new DateTime(2025, 3, 15),
                Status = EmployeeAccountStatus.Active
            };

            var inactiveEmp = new EmployeeProfile
            {
                Id = 2,
                UserId = "u2",
                User = user2,
                FullName = "Petar Stoyanov",
                Position = "Driver",
                HourlyRate = 18m,
                HireDate = new DateTime(2024, 10, 1),
                Status = EmployeeAccountStatus.Deactivated
            };

            var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var lastMonth = thisMonth.AddMonths(-1);

            await _context.Users.AddRangeAsync(user1, user2);
            await _context.WorkSites.AddAsync(site);
            await _context.HeavyMachines.AddAsync(machine);
            await _context.EmployeeProfiles.AddRangeAsync(activeEmp, inactiveEmp);

            await _context.DailyWorkLogs.AddRangeAsync(
                new DailyWorkLog
                {
                    Id = 1,
                    LogDate = thisMonth,
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    EmployeeProfileId = 1,
                    OperatorName = "Georgi Dimitrov",
                    HoursWorked = 6.0
                },
                new DailyWorkLog
                {
                    Id = 2,
                    LogDate = lastMonth,
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    EmployeeProfileId = 1,
                    OperatorName = "Georgi Dimitrov",
                    HoursWorked = 4.0
                });

            await _context.SaveChangesAsync();

            var activeOnly = await _service.GetAllAdminAsync(searchTerm: "bulldozer", status: EmployeeAccountStatus.Active);
            var georgi = activeOnly.Employees.Single();

            Assert.That(activeOnly.Employees.Count(), Is.EqualTo(1));
            Assert.That(georgi.FullName, Is.EqualTo("Georgi Dimitrov"));
            Assert.That(georgi.MonthlyHoursWorked, Is.EqualTo(6.0m));
            Assert.That(georgi.MonthlyEarnings, Is.EqualTo(150.0m));
            Assert.That(georgi.TotalHoursWorked, Is.EqualTo(10.0m));
            Assert.That(georgi.TotalEarnings, Is.EqualTo(250.0m));
        }

        [Test]
        public async Task UpdateAsync_UpdatesFieldsAndTrimsStrings_AndReturnsFalseIfMissing()
        {
            var user = new IdentityUser { Id = "u1", Email = "test@aleko.bg" };
            var employee = new EmployeeProfile
            {
                Id = 1,
                UserId = "u1",
                User = user,
                FullName = "Old Name",
                Position = "Old Position",
                PhoneNumber = "0888000000",
                HourlyRate = 15m,
                HireDate = new DateTime(2025, 1, 1),
                Status = EmployeeAccountStatus.Active
            };

            await _context.Users.AddAsync(user);
            await _context.EmployeeProfiles.AddAsync(employee);
            await _context.SaveChangesAsync();

            var editModel = new EmployeeEditFormModel
            {
                Id = 1,
                UserId = "u1",
                Email = "test@aleko.bg",
                FullName = "  New Name  ",
                Position = "  Senior Operator  ",
                PhoneNumber = "   ",
                HourlyRate = 28.5m,
                HireDate = new DateTime(2026, 2, 1),
                Status = EmployeeAccountStatus.Deactivated,
                Role = "Employee"
            };

            var updateResult = await _service.UpdateAsync(editModel);
            var missingResult = await _service.UpdateAsync(new EmployeeEditFormModel { Id = 999, FullName = "X", Position = "Y" });

            var saved = await _context.EmployeeProfiles.FindAsync(1);

            Assert.That(updateResult.Success, Is.True);
            Assert.That(missingResult.Success, Is.False);
            Assert.That(saved!.FullName, Is.EqualTo("New Name"));
            Assert.That(saved.Position, Is.EqualTo("Senior Operator"));
            Assert.That(saved.PhoneNumber, Is.Null);
            Assert.That(saved.HourlyRate, Is.EqualTo(28.5m));
            Assert.That(saved.Status, Is.EqualTo(EmployeeAccountStatus.Deactivated));
        }

        [Test]
        public async Task ToggleActiveStatusAsync_FlipsStatus_AndReturnsFalseWhenNotFound()
        {
            var user = new IdentityUser { Id = "u1", Email = "test@aleko.bg" };
            var employee = new EmployeeProfile
            {
                Id = 1,
                UserId = "u1",
                User = user,
                FullName = "Nikolay Kolev",
                Position = "Operator",
                HourlyRate = 20m,
                HireDate = DateTime.Today,
                Status = EmployeeAccountStatus.Active
            };

            await _context.Users.AddAsync(user);
            await _context.EmployeeProfiles.AddAsync(employee);
            await _context.SaveChangesAsync();

            var firstToggle = await _service.ToggleActiveStatusAsync(1);
            var afterFirst = (await _context.EmployeeProfiles.FindAsync(1))!.Status;

            var secondToggle = await _service.ToggleActiveStatusAsync(1);
            var afterSecond = (await _context.EmployeeProfiles.FindAsync(1))!.Status;

            var missingToggle = await _service.ToggleActiveStatusAsync(404);

            Assert.That(firstToggle, Is.True);
            Assert.That(afterFirst, Is.EqualTo(EmployeeAccountStatus.Deactivated));
            Assert.That(secondToggle, Is.True);
            Assert.That(afterSecond, Is.EqualTo(EmployeeAccountStatus.Active));
            Assert.That(missingToggle, Is.False);
        }

        [Test]
        public async Task GetDetailsAdminAsync_ReturnsProfileTotalsAndWorkLogs_AndNullWhenMissing()
        {
            var user = new IdentityUser { Id = "emp-details-1", Email = "details@aleko.bg" };
            var employee = new EmployeeProfile
            {
                Id = 50,
                UserId = "emp-details-1",
                User = user,
                FullName = "Nikolay Stoyanov",
                Position = "Bulldozer Operator",
                HourlyRate = 25m,
                HireDate = new DateTime(2025, 3, 15),
                Status = EmployeeAccountStatus.Active
            };
            var site = new WorkSite { Id = 1, Name = "Main Quarry", Location = "Pleven", Status = WorkSiteStatus.Active };
            var machine = new HeavyMachine { Id = 1, Model = "Komatsu D65", InventoryNumber = "BD-01", IsOperational = true };

            var thisMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var twoMonthsAgo = thisMonth.AddMonths(-2);

            await _context.Users.AddAsync(user);
            await _context.EmployeeProfiles.AddAsync(employee);
            await _context.WorkSites.AddAsync(site);
            await _context.HeavyMachines.AddAsync(machine);
            await _context.DailyWorkLogs.AddRangeAsync(
                new DailyWorkLog
                {
                    Id = 1,
                    LogDate = thisMonth,
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    EmployeeProfileId = 50,
                    OperatorName = "Nikolay Stoyanov",
                    HoursWorked = 8.0,
                    FuelConsumedLiters = 90.0
                },
                new DailyWorkLog
                {
                    Id = 2,
                    LogDate = twoMonthsAgo,
                    WorkSiteId = 1,
                    HeavyMachineId = 1,
                    EmployeeProfileId = 50,
                    OperatorName = "Nikolay Stoyanov",
                    HoursWorked = 4.0,
                    FuelConsumedLiters = 45.0
                });

            await _context.SaveChangesAsync();

            var details = await _service.GetDetailsAdminAsync(50);
            var missing = await _service.GetDetailsAdminAsync(9999);

            Assert.That(missing, Is.Null);
            Assert.That(details, Is.Not.Null);
            Assert.That(details!.TotalShiftsCount, Is.EqualTo(2));
            Assert.That(details.MonthlyHoursWorked, Is.EqualTo(8.0m));
            Assert.That(details.MonthlyEarnings, Is.EqualTo(200.0m));
            Assert.That(details.Profile.TotalHoursWorked, Is.EqualTo(12.0m));
            Assert.That(details.Profile.TotalEarnings, Is.EqualTo(300.0m));
            Assert.That(details.WorkLogs.Count, Is.EqualTo(2));
        }

        [Test]
        public async Task ToggleActiveStatusAsync_DeactivatingAndReactivating_SynchronizesUserLockoutAndSecurityStamp()
        {
            var user = new IdentityUser
            {
                Id = "lockout-user-1",
                UserName = "worker@aleko.bg",
                Email = "worker@aleko.bg",
                SecurityStamp = "initial-stamp"
            };
            await _context.Users.AddAsync(user);

            var profile = new EmployeeProfile
            {
                UserId = user.Id,
                FullName = "Georgi Petrov",
                Position = "Operator",
                HourlyRate = 22.00m,
                HireDate = DateTime.Today,
                Status = EmployeeAccountStatus.Active
            };
            await _context.EmployeeProfiles.AddAsync(profile);
            await _context.SaveChangesAsync();

            var deactivatedResult = await _service.ToggleActiveStatusAsync(profile.Id);

            Assert.That(deactivatedResult, Is.True);
            Assert.That(profile.Status, Is.EqualTo(EmployeeAccountStatus.Deactivated));
            Assert.That(user.LockoutEnabled, Is.True);
            Assert.That(user.LockoutEnd, Is.EqualTo(DateTimeOffset.MaxValue));
            Assert.That(user.SecurityStamp, Is.Not.EqualTo("initial-stamp"));

            var deactivatedStamp = user.SecurityStamp;

            var reactivatedResult = await _service.ToggleActiveStatusAsync(profile.Id);

            Assert.That(reactivatedResult, Is.True);
            Assert.That(profile.Status, Is.EqualTo(EmployeeAccountStatus.Active));
            Assert.That(user.LockoutEnd, Is.Null);
            Assert.That(user.SecurityStamp, Is.Not.EqualTo(deactivatedStamp));
        }

        [Test]
        public async Task ToggleAdminRoleAsync_PromotesEmployeeToAdministrator_AndDemotesBack()
        {
            const string adminRoleId = "role-admin";
            const string employeeRoleId = "role-employee";
            const string actingAdminId = "acting-admin";
            const string targetUserId = "target-operator";

            await _context.Roles.AddRangeAsync(
                new IdentityRole { Id = adminRoleId, Name = "Administrator", NormalizedName = "ADMINISTRATOR" },
                new IdentityRole { Id = employeeRoleId, Name = "Employee", NormalizedName = "EMPLOYEE" });

            var targetUser = new IdentityUser
            {
                Id = targetUserId,
                UserName = "operator@aleko.bg",
                Email = "operator@aleko.bg",
                SecurityStamp = "initial-stamp"
            };

            await _context.Users.AddAsync(targetUser);
            await _context.UserRoles.AddAsync(new IdentityUserRole<string>
            {
                UserId = targetUserId,
                RoleId = employeeRoleId
            });

            var profile = new EmployeeProfile
            {
                UserId = targetUserId,
                FullName = "Ivan Petrov",
                Position = "Excavator Operator",
                HourlyRate = 22.00m,
                HireDate = new DateTime(2026, 5, 1),
                Status = EmployeeAccountStatus.Active
            };

            await _context.EmployeeProfiles.AddAsync(profile);
            await _context.SaveChangesAsync();

            var promoteResult = await _service.ToggleAdminRoleAsync(profile.Id, actingAdminId);

            Assert.That(promoteResult.Success, Is.True);
            Assert.That(promoteResult.ErrorMessage, Is.Null);
            Assert.That(
                await _context.UserRoles.AnyAsync(ur => ur.UserId == targetUserId && ur.RoleId == adminRoleId),
                Is.True);
            Assert.That(
                await _context.UserRoles.AnyAsync(ur => ur.UserId == targetUserId && ur.RoleId == employeeRoleId),
                Is.False);
            Assert.That(targetUser.SecurityStamp, Is.Not.EqualTo("initial-stamp"));

            var demoteResult = await _service.ToggleAdminRoleAsync(profile.Id, actingAdminId);

            Assert.That(demoteResult.Success, Is.True);
            Assert.That(demoteResult.ErrorMessage, Is.Null);
            Assert.That(
                await _context.UserRoles.AnyAsync(ur => ur.UserId == targetUserId && ur.RoleId == employeeRoleId),
                Is.True);
            Assert.That(
                await _context.UserRoles.AnyAsync(ur => ur.UserId == targetUserId && ur.RoleId == adminRoleId),
                Is.False);
        }

        [Test]
        public async Task ToggleAdminRoleAsync_AndUpdateAsync_BlockSelfDemotion()
        {
            const string adminRoleId = "role-admin-self";
            const string selfUserId = "self-admin";

            await _context.Roles.AddAsync(
                new IdentityRole { Id = adminRoleId, Name = "Administrator", NormalizedName = "ADMINISTRATOR" });

            var selfUser = new IdentityUser
            {
                Id = selfUserId,
                UserName = "admin@aleko.bg",
                Email = "admin@aleko.bg"
            };

            await _context.Users.AddAsync(selfUser);
            await _context.UserRoles.AddAsync(new IdentityUserRole<string>
            {
                UserId = selfUserId,
                RoleId = adminRoleId
            });

            var profile = new EmployeeProfile
            {
                UserId = selfUserId,
                FullName = "Aleko Ivanov",
                Position = "Fleet Manager",
                HourlyRate = 32.00m,
                HireDate = new DateTime(2024, 3, 15),
                Status = EmployeeAccountStatus.Active
            };

            await _context.EmployeeProfiles.AddAsync(profile);
            await _context.SaveChangesAsync();

            var toggleResult = await _service.ToggleAdminRoleAsync(profile.Id, selfUserId);

            Assert.That(toggleResult.Success, Is.False);
            Assert.That(toggleResult.ErrorMessage, Does.Contain("own Administrator role"));
            Assert.That(
                await _context.UserRoles.AnyAsync(ur => ur.UserId == selfUserId && ur.RoleId == adminRoleId),
                Is.True);

            var editModel = new EmployeeEditFormModel
            {
                Id = profile.Id,
                UserId = selfUserId,
                Email = "admin@aleko.bg",
                FullName = "Aleko Ivanov",
                Position = "Fleet Manager",
                HourlyRate = 32.00m,
                HireDate = new DateTime(2024, 3, 15),
                Status = EmployeeAccountStatus.Active,
                Role = "Employee"
            };

            var updateResult = await _service.UpdateAsync(editModel, selfUserId);

            Assert.That(updateResult.Success, Is.False);
            Assert.That(updateResult.ErrorMessage, Does.Contain("own Administrator role"));
        }
    }
}
