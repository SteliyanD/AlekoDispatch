using AlekoDispatch.ViewModels.Maintenance;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AlekoDispatch.Services
{
    public interface IMaintenanceService
    {
        Task<MaintenanceQueryViewModel> GetAllAsync(
            int? heavyMachineId,
            string? searchTerm,
            int currentPage = 1,
            int pageSize = 10);

        Task<MaintenanceRecordFormModel?> GetCreateFormAsync(int? machineId = null);

        Task<IEnumerable<SelectListItem>> GetMachinesSelectListAsync();

        Task<bool> CreateAsync(MaintenanceRecordFormModel model);

        Task<int?> DeleteAsync(int id);
    }
}