namespace AlekoDispatch.ViewModels.Employees
{
    public class EmployeeAdminQueryViewModel
    {
        public string? SearchTerm { get; set; }
        public bool? IsActive { get; set; }

        public IEnumerable<EmployeeProfileViewModel> Employees { get; set; }
            = new List<EmployeeProfileViewModel>();
    }
}