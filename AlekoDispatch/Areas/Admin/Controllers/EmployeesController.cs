using System.Security.Claims;
using AlekoDispatch.Data.Enums;
using AlekoDispatch.Services;
using AlekoDispatch.ViewModels.Employees;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlekoDispatch.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Administrator")]
    public class EmployeesController : Controller
    {
        private readonly IEmployeeService _employeeService;

        public EmployeesController(IEmployeeService employeeService)
        {
            _employeeService = employeeService;
        }

        // GET: /Admin/Employees
        [HttpGet]
        public async Task<IActionResult> Index(
            [FromQuery] string? searchTerm,
            [FromQuery] EmployeeAccountStatus? status,
            [FromQuery] string? role,
            [FromQuery] int currentPage = 1)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var model = await _employeeService.GetAllAdminAsync(searchTerm, status, role, currentUserId, currentPage);
            return View(model);
        }

        // GET: /Admin/Employees/Details/{id}
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var model = await _employeeService.GetDetailsAdminAsync(id);
            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        // GET: /Admin/Employees/Edit/{id}
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await _employeeService.GetForEditAsync(id);
            if (model == null)
            {
                return NotFound();
            }

            ViewBag.IsSelf = model.UserId == User.FindFirstValue(ClaimTypes.NameIdentifier);
            return View(model);
        }

        // POST: /Admin/Employees/Edit/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EmployeeEditFormModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            ViewBag.IsSelf = model.UserId == currentUserId;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var (success, errorMessage) = await _employeeService.UpdateAsync(model, currentUserId);
            if (!success)
            {
                if (!string.IsNullOrEmpty(errorMessage))
                {
                    ModelState.AddModelError(string.Empty, errorMessage);
                    return View(model);
                }

                return NotFound();
            }

            TempData["SuccessMessage"] = $"Employee profile for {model.FullName} was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Employees/ToggleActive/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var toggled = await _employeeService.ToggleActiveStatusAsync(id);
            if (!toggled)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = "Employee status updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Admin/Employees/ToggleRole/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleRole(int id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var (success, errorMessage) = await _employeeService.ToggleAdminRoleAsync(id, currentUserId);

            if (!success)
            {
                TempData["ErrorMessage"] = errorMessage ?? "Unable to update employee role.";
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = "Employee role updated successfully.";
            return RedirectToAction(nameof(Index));
        }
    }
}
