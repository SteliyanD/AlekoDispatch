using AlekoDispatch.Data.Enums;

namespace AlekoDispatch.ViewModels.WorkSites
{
    public class WorkSiteQueryViewModel
    {
        public string? SearchTerm { get; set; }

        public WorkSiteStatus? Status { get; set; }

        public string SortOrder { get; set; } = "date_desc";

        public int CurrentPage { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        public int TotalSites { get; set; }

        public int TotalPages => (int)Math.Ceiling((double)TotalSites / PageSize);

        public IEnumerable<WorkSiteIndexViewModel> WorkSites { get; set; } = new List<WorkSiteIndexViewModel>();
    }
}