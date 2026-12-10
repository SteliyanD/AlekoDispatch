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
    }
}