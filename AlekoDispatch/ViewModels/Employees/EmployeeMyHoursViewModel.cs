using AlekoDispatch.ViewModels.DailyWorkLogs;

namespace AlekoDispatch.ViewModels.Employees
{
    public class EmployeeMyHoursViewModel
    {
        public EmployeeProfileViewModel Profile { get; set; } = null!;
        public IEnumerable<DailyWorkLogIndexViewModel> WorkLogs { get; set; }
            = new List<DailyWorkLogIndexViewModel>();
    }
}