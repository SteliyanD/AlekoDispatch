using AlekoDispatch.Data;
using AlekoDispatch.Data.Models;
using AlekoDispatch.ViewModels.Maintenance;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AlekoDispatch.Services
{
    public class MaintenanceService : IMaintenanceService
    {
        private readonly ApplicationDbContext _context;

        public MaintenanceService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<MaintenanceQueryViewModel> GetAllAsync(
            int? heavyMachineId,
            string? searchTerm,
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

            var query = _context.MaintenanceRecords
                .AsNoTracking()
                .AsQueryable();

            if (heavyMachineId.HasValue)
            {
                query = query.Where(r => r.HeavyMachineId == heavyMachineId.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                string term = searchTerm.Trim().ToLower();
                query = query.Where(r =>
                    r.Description.ToLower().Contains(term) ||
                    r.PerformedBy.ToLower().Contains(term) ||
                    r.HeavyMachine.Model.ToLower().Contains(term) ||
                    r.HeavyMachine.InventoryNumber.ToLower().Contains(term));
            }

            int totalRecords = await query.CountAsync();
            decimal totalCost = totalRecords > 0
                ? await query.SumAsync(r => r.Cost)
                : 0m;

            int totalPages = totalRecords == 0
                ? 1
                : (int)Math.Ceiling((double)totalRecords / pageSize);

            if (currentPage > totalPages)
            {
                currentPage = totalPages;
            }

            var records = await query
                .OrderByDescending(r => r.MaintenanceDate)
                .ThenByDescending(r => r.Id)
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .Select(r => new MaintenanceRecordListViewModel
                {
                    Id = r.Id,
                    HeavyMachineId = r.HeavyMachineId,
                    MachineName = r.HeavyMachine.Model,
                    MachineInventoryNumber = r.HeavyMachine.InventoryNumber,
                    MaintenanceDate = r.MaintenanceDate.ToString("dd.MM.yyyy"),
                    Description = r.Description,
                    Cost = r.Cost,
                    EngineHoursAtService = r.EngineHoursAtService,
                    PerformedBy = r.PerformedBy
                })
                .ToListAsync();

            var machines = await GetMachinesSelectListAsync();

            return new MaintenanceQueryViewModel
            {
                HeavyMachineId = heavyMachineId,
                SearchTerm = searchTerm,
                CurrentPage = currentPage,
                PageSize = pageSize,
                TotalRecords = totalRecords,
                TotalCost = totalCost,
                Machines = machines,
                Records = records
            };
        }

        public async Task<IEnumerable<SelectListItem>> GetMachinesSelectListAsync()
        {
            return await _context.HeavyMachines
                .AsNoTracking()
                .OrderBy(m => m.Model)
                .Select(m => new SelectListItem
                {
                    Value = m.Id.ToString(),
                    Text = $"{m.Model} ({m.InventoryNumber})"
                })
                .ToListAsync();
        }

        public async Task<MaintenanceRecordFormModel?> GetCreateFormAsync(int? machineId = null)
        {
            var machines = await GetMachinesSelectListAsync();

            if (!machineId.HasValue)
            {
                return new MaintenanceRecordFormModel
                {
                    MaintenanceDate = DateTime.Today,
                    Machines = machines
                };
            }

            var machine = await _context.HeavyMachines
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == machineId.Value);

            if (machine == null)
            {
                return null;
            }

            return new MaintenanceRecordFormModel
            {
                HeavyMachineId = machine.Id,
                MachineDisplayName = $"{machine.Model} [{machine.InventoryNumber}]",
                MaintenanceDate = DateTime.Today,
                EngineHoursAtService = machine.CurrentEngineHours,
                Machines = machines
            };
        }

        public async Task<bool> CreateAsync(MaintenanceRecordFormModel model)
        {
            var machineExists = await _context.HeavyMachines
                .AnyAsync(m => m.Id == model.HeavyMachineId);

            if (!machineExists)
            {
                return false;
            }

            var record = new MaintenanceRecord
            {
                HeavyMachineId = model.HeavyMachineId,
                MaintenanceDate = model.MaintenanceDate,
                Description = model.Description.Trim(),
                Cost = model.Cost,
                EngineHoursAtService = model.EngineHoursAtService,
                PerformedBy = model.PerformedBy.Trim()
            };

            await _context.MaintenanceRecords.AddAsync(record);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<int?> DeleteAsync(int id)
        {
            var record = await _context.MaintenanceRecords.FindAsync(id);
            if (record == null)
            {
                return null;
            }

            int machineId = record.HeavyMachineId;
            _context.MaintenanceRecords.Remove(record);
            await _context.SaveChangesAsync();
            return machineId;
        }
    }
}