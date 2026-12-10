using AlekoDispatch.ViewModels.DailyWorkLogs;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AlekoDispatch.ViewModels.Employees
{
    public class EmployeeMyHoursViewModel
    {
        public EmployeeProfileViewModel Profile { get; set; } = null!;

        public int? Year { get; set; }
        public int? Month { get; set; }
        public int? WorkSiteId { get; set; }
        public bool ShowAllTime { get; set; }

        public decimal FilteredHoursWorked { get; set; }
        public decimal FilteredEarnings { get; set; }

        public IEnumerable<SelectListItem> WorkSites { get; set; }
            = new List<SelectListItem>();

        public IEnumerable<DailyWorkLogIndexViewModel> WorkLogs { get; set; }
            = new List<DailyWorkLogIndexViewModel>();
    }
}