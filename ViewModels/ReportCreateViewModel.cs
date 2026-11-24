
using System.ComponentModel.DataAnnotations;

namespace AquaDetect.ViewModels
{
    public class ReportCreateViewModel
    {
        [Required]
        [StringLength(500, MinimumLength = 10)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(200)]
        public string Location { get; set; } = string.Empty;

        [Required]
        public string Severity { get; set; } = string.Empty;
    }
}
