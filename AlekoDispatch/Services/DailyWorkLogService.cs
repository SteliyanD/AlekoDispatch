using AlekoDispatch.Data;
using AlekoDispatch.Data.Enums;
using AlekoDispatch.Data.Models;
using AlekoDispatch.ViewModels.DailyWorkLogs;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AlekoDispatch.Services
{
    public class DailyWorkLogService : IDailyWorkLogService
    {
        private readonly ApplicationDbContext _context;

        public DailyWorkLogService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DailyWorkLogQueryViewModel> GetAllAsync(
            int? workSiteId = null,
            int? heavyMachineId = null,
            string? searchTerm = null,
            int currentPage = 1,
            int pageSize = 10)
        {
            if (currentPage < 1)
            {
                currentPage = 1;
            }

            if (pageSize < 1)
            {
                pageSize = 10;
            }

            var query = _context.DailyWorkLogs
                .AsNoTracking()
                .AsQueryable();

            if (workSiteId.HasValue)
            {
                query = query.Where(l => l.WorkSiteId == workSiteId.Value);
            }

            if (heavyMachineId.HasValue)
            {
                query = query.Where(l => l.HeavyMachineId == heavyMachineId.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var normalizedSearch = searchTerm.Trim().ToLower();
                query = query.Where(l =>
                    l.OperatorName.ToLower().Contains(normalizedSearch) ||
                    (l.Notes != null && l.Notes.ToLower().Contains(normalizedSearch)));
            }

            var totalLogs = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalLogs / pageSize);

            if (totalPages > 0 && currentPage > totalPages)
            {
                currentPage = totalPages;
            }

            var logs = await query
                .OrderByDescending(l => l.LogDate)
                .ThenByDescending(l => l.Id)
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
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

            return new DailyWorkLogQueryViewModel
            {
                WorkSiteId = workSiteId,
                HeavyMachineId = heavyMachineId,
                SearchTerm = searchTerm,
                CurrentPage = currentPage,
                PageSize = pageSize,
                TotalLogs = totalLogs,
                WorkSites = await GetWorkSitesSelectListAsync(),
                Machines = await GetAllMachinesSelectListAsync(),
                Logs = logs
            };
        }

        public async Task<DailyWorkLogFormModel> GetNewLogFormModelAsync(string? defaultOperatorName = null)
        {
            return new DailyWorkLogFormModel
            {
                LogDate = DateTime.Today,
                OperatorName = defaultOperatorName ?? string.Empty,
                AvailableWorkSites = await GetActiveWorkSitesSelectListAsync(),
                AvailableMachines = await GetOperationalMachinesSelectListAsync()
            };
        }

        public async Task CreateAsync(DailyWorkLogFormModel model, string userId, string? fallbackOperatorName = null)
        {
            var machine = await _context.HeavyMachines.FindAsync(model.HeavyMachineId);
            if (machine == null || !machine.IsOperational)
            {
                throw new InvalidOperationException("Selected machine does not exist or is not operational.");
            }

            var workSite = await _context.WorkSites.FindAsync(model.WorkSiteId);
            if (workSite == null || workSite.Status != WorkSiteStatus.Active)
            {
                throw new InvalidOperationException("Work logs can only be recorded for active work sites.");
            }

            var employeeProfile = await _context.EmployeeProfiles
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employeeProfile != null && employeeProfile.Status != EmployeeAccountStatus.Active)
            {
                throw new InvalidOperationException("Your employee profile is inactive. You cannot record new work logs.");
            }

            var operatorName = employeeProfile?.FullName
                ?? fallbackOperatorName
                ?? "Unknown Operator";

            var log = new DailyWorkLog
            {
                LogDate = model.LogDate,
                WorkSiteId = model.WorkSiteId,
                HeavyMachineId = model.HeavyMachineId,
                EmployeeProfileId = employeeProfile?.Id,
                HoursWorked = model.HoursWorked,
                FuelConsumedLiters = model.FuelConsumedLiters,
                DebrisHauledTons = model.DebrisHauledTons,
                OperatorName = operatorName,
                Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim()
            };

            await _context.DailyWorkLogs.AddAsync(log);

            machine.CurrentEngineHours += model.HoursWorked;
            machine.CurrentWorkSiteId = model.WorkSiteId;

            await _context.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var log = await _context.DailyWorkLogs.FindAsync(id);
            if (log == null)
            {
                return false;
            }

            var machine = await _context.HeavyMachines.FindAsync(log.HeavyMachineId);
            if (machine != null)
            {
                if (machine.CurrentEngineHours < log.HoursWorked)
                {
                    throw new InvalidOperationException(
                        "The machine's current engine hours are lower than the hours recorded in this work log. The work log cannot be deleted safely.");
                }

                machine.CurrentEngineHours -= log.HoursWorked;
            }

            _context.DailyWorkLogs.Remove(log);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<SelectListItem>> GetWorkSitesSelectListAsync()
        {
            return await _context.WorkSites
                .AsNoTracking()
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = $"{s.Name} ({s.Location})"
                })
                .ToListAsync();
        }

        public async Task<IEnumerable<SelectListItem>> GetActiveWorkSitesSelectListAsync()
        {
            return await _context.WorkSites
                .AsNoTracking()
                .Where(s => s.Status == WorkSiteStatus.Active)
                .OrderBy(s => s.Name)
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = $"{s.Name} ({s.Location})"
                })
                .ToListAsync();
        }

        public async Task<IEnumerable<SelectListItem>> GetOperationalMachinesSelectListAsync()
        {
            return await _context.HeavyMachines
                .AsNoTracking()
                .Where(m => m.IsOperational)
                .OrderBy(m => m.Model)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = $"{m.Model} [{m.InventoryNumber}]"
                })
                .ToListAsync();
        }

        public async Task<IEnumerable<SelectListItem>> GetAllMachinesSelectListAsync()
        {
            return await _context.HeavyMachines
                .AsNoTracking()
                .OrderBy(m => m.Model)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = $"{m.Model} [{m.InventoryNumber}]"
                })
                .ToListAsync();
        }
    }
}