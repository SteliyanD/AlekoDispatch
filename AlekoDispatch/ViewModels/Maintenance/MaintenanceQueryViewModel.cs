using Microsoft.AspNetCore.Mvc.Rendering;

namespace AlekoDispatch.ViewModels.Maintenance
{
    public class MaintenanceQueryViewModel
    {
        public int? HeavyMachineId { get; set; }

        public string? SearchTerm { get; set; }

        public int CurrentPage { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        public int TotalRecords { get; set; }

        public int TotalPages => TotalRecords == 0
            ? 1
            : (int)Math.Ceiling((double)TotalRecords / PageSize);

        public decimal TotalCost { get; set; }

        public IEnumerable<SelectListItem> Machines { get; set; } = new List<SelectListItem>();

        public List<MaintenanceRecordListViewModel> Records { get; set; } = new();
    }

    public class MaintenanceRecordListViewModel
    {
        public int Id { get; set; }

        public int HeavyMachineId { get; set; }

        public string MachineName { get; set; } = null!;

        public string MachineInventoryNumber { get; set; } = null!;

        public string MaintenanceDate { get; set; } = null!;

        public string Description { get; set; } = null!;

        public decimal Cost { get; set; }

        public double EngineHoursAtService { get; set; }

        public string PerformedBy { get; set; } = null!;
    }
}