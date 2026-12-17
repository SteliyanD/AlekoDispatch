using AlekoDispatch.Data.Enums;

namespace AlekoDispatch.ViewModels.HeavyMachines
{
    public class HeavyMachineQueryViewModel
    {
        public string? SearchTerm { get; set; }

        public MachineType? Category { get; set; }

        public bool? IsOperational { get; set; }

        public int CurrentPage { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        public int TotalMachines { get; set; }

        public int TotalPages => (int)Math.Ceiling((double)TotalMachines / PageSize);

        public IEnumerable<HeavyMachineIndexViewModel> Machines { get; set; } = new List<HeavyMachineIndexViewModel>();
    }
}