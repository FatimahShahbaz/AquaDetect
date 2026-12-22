
using AquaDetect.Models;

namespace AquaDetect.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int OpenReports { get; set; }
        public int CriticalReports { get; set; }
        public int DuplicatesToReview { get; set; }
        public int ResolvedReports { get; set; }

        // Reports displayed in the main table
        public List<Report> Reports { get; set; } = new();

        // Reports awaiting duplicate review
        public List<Report> PotentialDuplicateReports { get; set; } = new();

        // Search and filters
        public string? SearchTerm { get; set; }
        public string? SelectedSeverity { get; set; }
        public string? SelectedStatus { get; set; }

        // Pagination
        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; }
        public int PageSize { get; set; } = 10;
        public int TotalFilteredReports { get; set; }
    }
}
