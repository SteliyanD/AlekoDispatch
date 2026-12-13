using AlekoDispatch.ViewModels.Maintenance;

namespace AlekoDispatch.Services
{
    public interface IMaintenanceService
    {
        Task<MaintenanceRecordFormModel?> GetCreateFormAsync(int machineId);

        Task<bool> CreateAsync(MaintenanceRecordFormModel model);

        Task<int?> DeleteAsync(int id);
    }
}