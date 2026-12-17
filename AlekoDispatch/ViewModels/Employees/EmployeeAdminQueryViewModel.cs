using AlekoDispatch.Data.Enums;

namespace AlekoDispatch.ViewModels.Employees
{
    public class EmployeeAdminQueryViewModel
    {
        public string? SearchTerm { get; set; }
        public EmployeeAccountStatus? Status { get; set; }
        public string? Role { get; set; }
        public string? CurrentUserId { get; set; }

        public int CurrentPage { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalEmployees { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalEmployees / PageSize);

        public IEnumerable<EmployeeProfileViewModel> Employees { get; set; }
            = new List<EmployeeProfileViewModel>();
    }
}