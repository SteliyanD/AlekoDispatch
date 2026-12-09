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

        public async Task<EmployeeMyHoursViewModel?> GetMyHoursAsync(string userId)
        {
            var profile = await GetProfileByUserIdAsync(userId);
            if (profile == null)
            {
                return null;
            }

            var logs = await _context.DailyWorkLogs
                .AsNoTracking()
                .Where(l => l.EmployeeProfileId == profile.Id)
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

            return new EmployeeMyHoursViewModel
            {
                Profile = profile,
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