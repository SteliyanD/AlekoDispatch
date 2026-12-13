using AlekoDispatch.Data;
using AlekoDispatch.Data.Models;
using AlekoDispatch.ViewModels.Maintenance;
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

        public async Task<MaintenanceRecordFormModel?> GetCreateFormAsync(int machineId)
        {
            var machine = await _context.HeavyMachines
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == machineId);

            if (machine == null)
            {
                return null;
            }

            return new MaintenanceRecordFormModel
            {
                HeavyMachineId = machine.Id,
                MachineDisplayName = $"{machine.Model} [{machine.InventoryNumber}]",
                MaintenanceDate = DateTime.Today,
                EngineHoursAtService = machine.CurrentEngineHours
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