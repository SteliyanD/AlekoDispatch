using AlekoDispatch.Data.Enums;
using System.Security.Claims;
using AlekoDispatch.Services;
using AlekoDispatch.ViewModels.DailyWorkLogs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlekoDispatch.Controllers
{
    [Authorize]
    public class DailyWorkLogsController : Controller
    {
        private readonly IDailyWorkLogService _logService;
        private readonly IEmployeeService _employeeService;

        public DailyWorkLogsController(
            IDailyWorkLogService logService,
            IEmployeeService employeeService)
        {
            _logService = logService;
            _employeeService = employeeService;
        }

        // GET: /DailyWorkLogs
        [HttpGet]
        public async Task<IActionResult> Index(
            [FromQuery] int? workSiteId,
            [FromQuery] int? heavyMachineId,
            [FromQuery] string? searchTerm,
            [FromQuery] int currentPage = 1)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var profile = !string.IsNullOrEmpty(userId)
                ? await _employeeService.GetEntityByUserIdAsync(userId)
                : null;

            ViewBag.CanLogShift = profile == null || profile.Status == EmployeeAccountStatus.Active;

            var model = await _logService.GetAllAsync(workSiteId, heavyMachineId, searchTerm, currentPage);
            return View(model);
        }

        // GET: /DailyWorkLogs/MyHours
        [HttpGet]
        public async Task<IActionResult> MyHours(
            [FromQuery] int? year,
            [FromQuery] int? month,
            [FromQuery] int? workSiteId,
            [FromQuery] bool showAllTime = false)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var model = await _employeeService.GetMyHoursAsync(userId, year, month, workSiteId, showAllTime);
            if (model == null)
            {
                TempData["ErrorMessage"] = "No employee profile is linked to your account.";
                return RedirectToAction(nameof(Index));
            }

            return View(model);
        }

        // GET: /DailyWorkLogs/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var profile = !string.IsNullOrEmpty(userId)
                ? await _employeeService.GetEntityByUserIdAsync(userId)
                : null;

            if (profile != null && profile.Status != EmployeeAccountStatus.Active)
            {
                TempData["ErrorMessage"] = "Your operator profile is currently inactive. Contact an administrator to log new shifts.";
                return RedirectToAction(nameof(Index));
            }

            var defaultOperator = profile?.FullName ?? User.Identity?.Name;
            var model = await _logService.GetNewLogFormModelAsync(defaultOperator);
            return View(model);
        }

        // POST: /DailyWorkLogs/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DailyWorkLogFormModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            if (!ModelState.IsValid)
            {
                model.AvailableWorkSites = await _logService.GetActiveWorkSitesSelectListAsync();
                model.AvailableMachines = await _logService.GetOperationalMachinesSelectListAsync();
                return View(model);
            }

            try
            {
                await _logService.CreateAsync(model, userId, User.Identity?.Name);
                return RedirectToAction(nameof(MyHours));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                model.AvailableWorkSites = await _logService.GetActiveWorkSitesSelectListAsync();
                model.AvailableMachines = await _logService.GetOperationalMachinesSelectListAsync();
                return View(model);
            }
        }

        // POST: /DailyWorkLogs/Delete/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var success = await _logService.DeleteAsync(id);
                if (!success)
                {
                    return NotFound();
                }
            }
            catch (InvalidOperationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}