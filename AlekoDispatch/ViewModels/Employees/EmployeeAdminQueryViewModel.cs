using AlekoDispatch.Data.Enums;

namespace AlekoDispatch.ViewModels.Employees
{
    public class EmployeeAdminQueryViewModel
    {
        public string? SearchTerm { get; set; }
        public EmployeeAccountStatus? Status { get; set; }

        public IEnumerable<EmployeeProfileViewModel> Employees { get; set; }
            = new List<EmployeeProfileViewModel>();
    }
}
