using AlekoDispatch.Common;
using AlekoDispatch.Data;
using AlekoDispatch.Data.Enums;
using AlekoDispatch.Data.Models;
using AlekoDispatch.ViewModels.DailyWorkLogs;
using AlekoDispatch.ViewModels.Employees;
using Microsoft.AspNetCore.Identity;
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
            var profile = await _context.EmployeeProfiles
                .AsNoTracking()
                .Where(e => e.UserId == userId)
                .Select(e => new EmployeeProfileViewModel
                {
                    Id = e.Id,
                    UserId = e.UserId,
                    FullName = e.FullName,
                    Position = e.Position,
                    PhoneNumber = e.PhoneNumber,
                    Email = e.User.Email ?? string.Empty,
                    HourlyRate = e.HourlyRate,
                    HireDate = e.HireDate.ToString("dd.MM.yyyy"),
                    Status = e.Status,
                    TotalHoursWorked = e.WorkLogs.Sum(w => (decimal?)w.HoursWorked) ?? 0m,
                    TotalEarnings = (e.WorkLogs.Sum(w => (decimal?)w.HoursWorked) ?? 0m) * e.HourlyRate
                })
                .FirstOrDefaultAsync();

            if (profile != null)
            {
                profile.Role = await ResolveUserRoleAsync(profile.UserId);
            }

            return profile;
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
                .Where(e => e.Status == EmployeeAccountStatus.Active)
                .OrderBy(e => e.FullName)
                .Select(e => new SelectListItem
                {
                    Value = e.Id.ToString(),
                    Text = $"{e.FullName} ({e.Position})"
                })
                .ToListAsync();
        }

        public async Task<EmployeeAdminQueryViewModel> GetAllAdminAsync(
            string? searchTerm = null,
            EmployeeAccountStatus? status = null,
            string? role = null,
            string? currentUserId = null,
            int currentPage = 1,
            int pageSize = 10)
        {
            if (currentPage < 1) currentPage = 1;
            if (pageSize < 1) pageSize = 10;

            int currentYear = DateTime.Today.Year;
            int currentMonth = DateTime.Today.Month;

            var query = _context.EmployeeProfiles
                .AsNoTracking()
                .AsQueryable();

            if (status.HasValue)
            {
                query = query.Where(e => e.Status == status.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var normalizedSearch = searchTerm.Trim().ToLower();
                query = query.Where(e =>
                    e.FullName.ToLower().Contains(normalizedSearch) ||
                    e.Position.ToLower().Contains(normalizedSearch) ||
                    (e.User.Email != null && e.User.Email.ToLower().Contains(normalizedSearch)));
            }

            var employees = await query
                .OrderBy(e => e.Status)
                .ThenBy(e => e.FullName)
                .Select(e => new EmployeeProfileViewModel
                {
                    Id = e.Id,
                    UserId = e.UserId,
                    FullName = e.FullName,
                    Position = e.Position,
                    PhoneNumber = e.PhoneNumber,
                    Email = e.User.Email ?? string.Empty,
                    HourlyRate = e.HourlyRate,
                    HireDate = e.HireDate.ToString("dd.MM.yyyy"),
                    Status = e.Status,
                    MonthlyHoursWorked = e.WorkLogs
                        .Where(w => w.LogDate.Year == currentYear && w.LogDate.Month == currentMonth)
                        .Sum(w => (decimal?)w.HoursWorked) ?? 0m,
                    MonthlyEarnings = (e.WorkLogs
                        .Where(w => w.LogDate.Year == currentYear && w.LogDate.Month == currentMonth)
                        .Sum(w => (decimal?)w.HoursWorked) ?? 0m) * e.HourlyRate,
                    TotalHoursWorked = e.WorkLogs.Sum(w => (decimal?)w.HoursWorked) ?? 0m,
                    TotalEarnings = (e.WorkLogs.Sum(w => (decimal?)w.HoursWorked) ?? 0m) * e.HourlyRate
                })
                .ToListAsync();

            var adminRoleId = await _context.Roles
                .Where(r => r.Name == "Administrator")
                .Select(r => r.Id)
                .FirstOrDefaultAsync();

            var adminUserIds = adminRoleId == null
                ? new HashSet<string>()
                : (await _context.UserRoles
                    .Where(ur => ur.RoleId == adminRoleId)
                    .Select(ur => ur.UserId)
                    .ToListAsync()).ToHashSet();

            foreach (var emp in employees)
            {
                emp.Role = adminUserIds.Contains(emp.UserId) ? "Administrator" : "Employee";
            }

            if (!string.IsNullOrWhiteSpace(role))
            {
                employees = employees
                    .Where(e => string.Equals(e.Role, role.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            int totalEmployees = employees.Count;
            int totalPages = Math.Max(1, (int)Math.Ceiling((double)totalEmployees / pageSize));
            if (currentPage > totalPages) currentPage = totalPages;

            employees = employees
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return new EmployeeAdminQueryViewModel
            {
                SearchTerm = searchTerm,
                Status = status,
                Role = role,
                CurrentUserId = currentUserId,
                CurrentPage = currentPage,
                PageSize = pageSize,
                TotalEmployees = totalEmployees,
                Employees = employees
            };
        }

        public async Task<EmployeeDetailsViewModel?> GetDetailsAdminAsync(int id)
        {
            int currentYear = DateTime.Today.Year;
            int currentMonth = DateTime.Today.Month;

            var details = await _context.EmployeeProfiles
                .AsNoTracking()
                .Where(e => e.Id == id)
                .Select(e => new EmployeeDetailsViewModel
                {
                    Profile = new EmployeeProfileViewModel
                    {
                        Id = e.Id,
                        UserId = e.UserId,
                        FullName = e.FullName,
                        Position = e.Position,
                        PhoneNumber = e.PhoneNumber,
                        Email = e.User.Email ?? string.Empty,
                        HourlyRate = e.HourlyRate,
                        HireDate = e.HireDate.ToString("dd.MM.yyyy"),
                        Status = e.Status,
                        TotalHoursWorked = e.WorkLogs.Sum(w => (decimal?)w.HoursWorked) ?? 0m,
                        TotalEarnings = (e.WorkLogs.Sum(w => (decimal?)w.HoursWorked) ?? 0m) * e.HourlyRate
                    },
                    TotalShiftsCount = e.WorkLogs.Count,
                    MonthlyHoursWorked = e.WorkLogs
                        .Where(w => w.LogDate.Year == currentYear && w.LogDate.Month == currentMonth)
                        .Sum(w => (decimal?)w.HoursWorked) ?? 0m,
                    MonthlyEarnings = (e.WorkLogs
                        .Where(w => w.LogDate.Year == currentYear && w.LogDate.Month == currentMonth)
                        .Sum(w => (decimal?)w.HoursWorked) ?? 0m) * e.HourlyRate,
                    WorkLogs = e.WorkLogs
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
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (details != null)
            {
                details.Profile.Role = await ResolveUserRoleAsync(details.Profile.UserId);
            }

            return details;
        }

        public async Task<EmployeeEditFormModel?> GetForEditAsync(int id)
        {
            var formModel = await _context.EmployeeProfiles
                .AsNoTracking()
                .Where(e => e.Id == id)
                .Select(e => new EmployeeEditFormModel
                {
                    Id = e.Id,
                    UserId = e.UserId,
                    Email = e.User.Email ?? string.Empty,
                    FullName = e.FullName,
                    Position = e.Position,
                    PhoneNumber = e.PhoneNumber,
                    HourlyRate = e.HourlyRate,
                    HireDate = e.HireDate,
                    Status = e.Status
                })
                .FirstOrDefaultAsync();

            if (formModel != null)
            {
                formModel.Role = await ResolveUserRoleAsync(formModel.UserId);
            }

            return formModel;
        }

        public async Task<(bool Success, string? ErrorMessage)> UpdateAsync(
            EmployeeEditFormModel model,
            string? currentUserId = null)
        {
            var employee = await _context.EmployeeProfiles
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == model.Id);

            if (employee == null)
            {
                return (false, "Employee profile not found.");
            }

            string targetRole = model.Role == "Administrator" ? "Administrator" : "Employee";

            // Self-demotion & self-deactivation protection
            if (!string.IsNullOrEmpty(currentUserId) && employee.UserId == currentUserId)
            {
                if (targetRole != "Administrator")
                {
                    return (false, "You cannot remove your own Administrator role.");
                }

                if (model.Status != EmployeeAccountStatus.Active)
                {
                    return (false, "You cannot deactivate your own active administrator account.");
                }
            }

            bool statusChanged = employee.Status != model.Status;

            employee.FullName = model.FullName.Trim();
            employee.Position = model.Position.Trim();
            employee.PhoneNumber = PhoneNumberFormatter.Normalize(model.PhoneNumber);
            employee.HourlyRate = model.HourlyRate;
            employee.HireDate = model.HireDate;
            employee.Status = model.Status;

            if (employee.User != null)
            {
                if (statusChanged)
                {
                    SyncUserLockoutState(employee.User, employee.Status);
                }

                await ApplyUserRoleAsync(employee.User, targetRole);
            }

            await _context.SaveChangesAsync();
            return (true, null);
        }

        public async Task<bool> ToggleActiveStatusAsync(int id)
        {
            var employee = await _context.EmployeeProfiles
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null)
            {
                return false;
            }

            employee.Status = employee.Status == EmployeeAccountStatus.Active
                ? EmployeeAccountStatus.Deactivated
                : EmployeeAccountStatus.Active;

            if (employee.User != null)
            {
                SyncUserLockoutState(employee.User, employee.Status);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<(bool Success, string? ErrorMessage)> ToggleAdminRoleAsync(int id, string? currentUserId)
        {
            var employee = await _context.EmployeeProfiles
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employee == null || employee.User == null)
            {
                return (false, "Employee profile not found.");
            }

            bool isCurrentlyAdmin = await IsUserInRoleAsync(employee.UserId, "Administrator");

            if (isCurrentlyAdmin && !string.IsNullOrEmpty(currentUserId) && employee.UserId == currentUserId)
            {
                return (false, "You cannot remove your own Administrator role.");
            }

            string targetRole = isCurrentlyAdmin ? "Employee" : "Administrator";
            await ApplyUserRoleAsync(employee.User, targetRole);
            await _context.SaveChangesAsync();

            return (true, null);
        }

        private async Task<string> ResolveUserRoleAsync(string userId)
        {
            return await IsUserInRoleAsync(userId, "Administrator")
                ? "Administrator"
                : "Employee";
        }

        private async Task<bool> IsUserInRoleAsync(string userId, string roleName)
        {
            return await (from ur in _context.UserRoles
                          join r in _context.Roles on ur.RoleId equals r.Id
                          where ur.UserId == userId && r.Name == roleName
                          select ur).AnyAsync();
        }

        private async Task ApplyUserRoleAsync(IdentityUser user, string targetRole)
        {
            var roles = await _context.Roles
                .Where(r => r.Name == "Administrator" || r.Name == "Employee")
                .ToListAsync();

            var adminRole = roles.FirstOrDefault(r => r.Name == "Administrator");
            var employeeRole = roles.FirstOrDefault(r => r.Name == "Employee");

            if (adminRole == null || employeeRole == null)
            {
                return;
            }

            var existingLinks = await _context.UserRoles
                .Where(ur => ur.UserId == user.Id &&
                             (ur.RoleId == adminRole.Id || ur.RoleId == employeeRole.Id))
                .ToListAsync();

            string desiredRoleId = targetRole == "Administrator" ? adminRole.Id : employeeRole.Id;

            if (existingLinks.Count == 1 && existingLinks[0].RoleId == desiredRoleId)
            {
                return;
            }

            _context.UserRoles.RemoveRange(existingLinks);
            await _context.UserRoles.AddAsync(new IdentityUserRole<string>
            {
                UserId = user.Id,
                RoleId = desiredRoleId
            });

            user.SecurityStamp = Guid.NewGuid().ToString();
        }

        private static void SyncUserLockoutState(IdentityUser user, EmployeeAccountStatus status)
        {
            user.LockoutEnabled = true;
            user.LockoutEnd = status == EmployeeAccountStatus.Active ? null : DateTimeOffset.MaxValue;
            user.SecurityStamp = Guid.NewGuid().ToString();
        }
    }
}