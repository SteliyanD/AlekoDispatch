using AlekoDispatch.ViewModels.DailyWorkLogs;

namespace AlekoDispatch.ViewModels.Employees
{
    public class EmployeeDetailsViewModel
    {
        public EmployeeProfileViewModel Profile { get; set; } = null!;

        public int TotalShiftsCount { get; set; }

        public decimal MonthlyHoursWorked { get; set; }

        public decimal MonthlyEarnings { get; set; }

        public List<DailyWorkLogIndexViewModel> WorkLogs { get; set; } = new();
    }
}