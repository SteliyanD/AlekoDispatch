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
            [FromQuery] EmployeeAccountStatus? status)
        {
            var model = await _employeeService.GetAllAdminAsync(searchTerm, status);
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

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var updated = await _employeeService.UpdateAsync(model);
            if (!updated)
            {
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
    }
}