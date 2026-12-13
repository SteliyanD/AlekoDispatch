using AlekoDispatch.ViewModels.Maintenance;

namespace AlekoDispatch.Services
{
    public interface IMaintenanceService
    {
        Task<MaintenanceQueryViewModel> GetAllAsync(
            int? heavyMachineId,
            string? searchTerm,
            int currentPage = 1,
            int pageSize = 10);

        Task<MaintenanceRecordFormModel?> GetCreateFormAsync(int machineId);

        Task<bool> CreateAsync(MaintenanceRecordFormModel model);

        Task<int?> DeleteAsync(int id);
    }
}