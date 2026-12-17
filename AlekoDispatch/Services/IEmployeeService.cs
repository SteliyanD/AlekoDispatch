using AlekoDispatch.Data.Enums;
using AlekoDispatch.Data.Models;
using AlekoDispatch.ViewModels.Employees;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AlekoDispatch.Services
{
    public interface IEmployeeService
    {
        Task<EmployeeProfile?> GetEntityByUserIdAsync(string userId);
        Task<EmployeeProfileViewModel?> GetProfileByUserIdAsync(string userId);
        Task<EmployeeMyHoursViewModel?> GetMyHoursAsync(
            string userId,
            int? year = null,
            int? month = null,
            int? workSiteId = null,
            bool showAllTime = false);
        Task<IEnumerable<SelectListItem>> GetActiveEmployeesSelectListAsync();

        // Admin operations
        Task<EmployeeAdminQueryViewModel> GetAllAdminAsync(
            string? searchTerm = null,
            EmployeeAccountStatus? status = null,
            string? role = null,
            string? currentUserId = null,
            int currentPage = 1,
            int pageSize = 10);
        Task<EmployeeDetailsViewModel?> GetDetailsAdminAsync(int id);
        Task<EmployeeEditFormModel?> GetForEditAsync(int id);
        Task<(bool Success, string? ErrorMessage)> UpdateAsync(EmployeeEditFormModel model, string? currentUserId = null);
        Task<bool> ToggleActiveStatusAsync(int id);
        Task<(bool Success, string? ErrorMessage)> ToggleAdminRoleAsync(int id, string? currentUserId);
    }
}