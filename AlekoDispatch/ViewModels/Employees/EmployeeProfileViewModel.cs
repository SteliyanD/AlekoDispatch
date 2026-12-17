using AlekoDispatch.Data.Enums;

namespace AlekoDispatch.ViewModels.Employees
{
    public class EmployeeProfileViewModel
    {
        public int Id { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string FullName { get; set; } = null!;
        public string Position { get; set; } = null!;
        public string? PhoneNumber { get; set; }
        public string Email { get; set; } = null!;
        public string Role { get; set; } = "Employee";
        public decimal HourlyRate { get; set; }
        public string HireDate { get; set; } = null!;
        public EmployeeAccountStatus Status { get; set; }

        public decimal MonthlyHoursWorked { get; set; }
        public decimal MonthlyEarnings { get; set; }

        public decimal TotalHoursWorked { get; set; }
        public decimal TotalEarnings { get; set; }
    }
}
