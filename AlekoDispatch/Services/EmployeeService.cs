using AlekoDispatch.Data;
using AlekoDispatch.Data.Models;
using AlekoDispatch.ViewModels.DailyWorkLogs;
using AlekoDispatch.ViewModels.Employees;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AlekoDispatch.Services
{
    public class EmployeeService : IEmployeeService
    {
        private readonly ApplicationDbContext _context;

        public EmployeeService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<EmployeeProfile?> GetEntityByUserIdAsync(string userId)
        {
            return await _context.EmployeeProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);
        }

        public async Task<EmployeeProfileViewModel?> GetProfileByUserIdAsync(string userId)
        {
            return await _context.EmployeeProfiles
                .AsNoTracking()
                .Where(e => e.UserId == userId)
                .Select(e => new EmployeeProfileViewModel
                {
                    Id = e.Id,
                    FullName = e.FullName,
                    Position = e.Position,
                    PhoneNumber = e.PhoneNumber,
                    Email = e.User.Email ?? string.Empty,
                    HourlyRate = e.HourlyRate,
                    HireDate = e.HireDate.ToString("dd.MM.yyyy"),
                    IsActive = e.IsActive,
                    TotalHoursWorked = e.WorkLogs.Sum(w => (decimal?)w.HoursWorked) ?? 0m,
                    TotalEarnings = (e.WorkLogs.Sum(w => (decimal?)w.HoursWorked) ?? 0m) * e.HourlyRate
                })
                .FirstOrDefaultAsync();
        }

        public async Task<EmployeeMyHoursViewModel?> GetMyHoursAsync(
            string userId,
            int? year = null,
            int? month = null,
            int? workSiteId = null,
            bool showAllTime = false)
        {
            var profile = await GetProfileByUserIdAsync(userId);
            if (profile == null)
            {
                return null;
            }

            int? activeYear = showAllTime ? null : (year ?? DateTime.Today.Year);
            int? activeMonth = showAllTime ? null : (month ?? DateTime.Today.Month);

            var query = _context.DailyWorkLogs
                .AsNoTracking()
                .Where(l => l.EmployeeProfileId == profile.Id);

            if (activeYear.HasValue)
            {
                query = query.Where(l => l.LogDate.Year == activeYear.Value);
            }

            if (activeMonth.HasValue)
            {
                query = query.Where(l => l.LogDate.Month == activeMonth.Value);
            }

            if (workSiteId.HasValue)
            {
                query = query.Where(l => l.WorkSiteId == workSiteId.Value);
            }

            var logs = await query
                .OrderByDescending(l => l.LogDate)
                .ThenByDescending(l => l.Id)
                .Select(l => new DailyWorkLogIndexViewModel
                {
                    Id = l.Id,
                    LogDate = l.LogDate.ToString("dd.MM.yyyy"),
                    WorkSiteId = l.WorkSiteId,
                    WorkSiteName = l.WorkSite.Name,
                    HeavyMachineId = l.HeavyMachineId,
                    MachineName = l.HeavyMachine.Model,
                    MachineInventoryNumber = l.HeavyMachine.InventoryNumber,
                    OperatorName = l.OperatorName,
                    HoursWorked = l.HoursWorked,
                    FuelConsumedLiters = l.FuelConsumedLiters,
                    DebrisHauledTons = l.DebrisHauledTons,
                    Notes = l.Notes
                })
                .ToListAsync();

            var filteredHours = logs.Sum(l => (decimal)l.HoursWorked);

            var workSites = await _context.WorkSites
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = $"{s.Name} ({s.Location})"
                })
                .ToListAsync();

            return new EmployeeMyHoursViewModel
            {
                Profile = profile,
                Year = activeYear,
                Month = activeMonth,
                WorkSiteId = workSiteId,
                ShowAllTime = showAllTime,
                FilteredHoursWorked = filteredHours,
                FilteredEarnings = filteredHours * profile.HourlyRate,
                WorkSites = workSites,
                WorkLogs = logs
            };
        }

        public async Task<IEnumerable<SelectListItem>> GetActiveEmployeesSelectListAsync()
        {
            return await _context.EmployeeProfiles
                .AsNoTracking()
                .Where(e => e.IsActive)
                .OrderBy(e => e.FullName)
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = $"{e.FullName} ({e.Position})"
                })
                .ToListAsync();
        }
    }
}