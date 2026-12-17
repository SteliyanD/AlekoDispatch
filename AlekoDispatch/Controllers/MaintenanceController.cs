using AlekoDispatch.Services;
using AlekoDispatch.ViewModels.Maintenance;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AlekoDispatch.Controllers
{
    [Authorize]
    public class MaintenanceController : Controller
    {
        private readonly IMaintenanceService _maintenanceService;

        public MaintenanceController(IMaintenanceService maintenanceService)
        {
            _maintenanceService = maintenanceService;
        }

        // GET: /Maintenance
        [HttpGet]
        public async Task<IActionResult> Index(
            [FromQuery] int? heavyMachineId,
            [FromQuery] string? searchTerm,
            [FromQuery] int currentPage = 1)
        {
            var model = await _maintenanceService.GetAllAsync(
                heavyMachineId,
                searchTerm,
                currentPage);

            return View(model);
        }

        // GET: /Maintenance/Create or /Maintenance/Create?machineId=1
        [HttpGet]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(int? machineId = null)
        {
            var model = await _maintenanceService.GetCreateFormAsync(machineId);
            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        // POST: /Maintenance/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Create(MaintenanceRecordFormModel model)
        {
            if (!ModelState.IsValid)
            {
                model.Machines = await _maintenanceService.GetMachinesSelectListAsync();
                return View(model);
            }

            var created = await _maintenanceService.CreateAsync(model);
            if (!created)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = "Maintenance record added successfully.";
            return RedirectToAction("Details", "HeavyMachines", new { id = model.HeavyMachineId });
        }

        // POST: /Maintenance/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> Delete(int id)
        {
            var machineId = await _maintenanceService.DeleteAsync(id);
            if (!machineId.HasValue)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] = "Maintenance record deleted.";
            return RedirectToAction("Details", "HeavyMachines", new { id = machineId.Value });
        }
    }
}