
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace AquaDetect.ViewModels
{
    public class ReportCreateViewModel
    {
        [Required]
        [StringLength(500, MinimumLength = 10)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(500)]
        public string Location { get; set; } = string.Empty;

        [Required]
        public string Severity { get; set; } = string.Empty;

        public IFormFile? Photo { get; set; }

        [Required(ErrorMessage = "Please select a location on the map.")]
        [Range(-90, 90, ErrorMessage = "Invalid latitude.")]
        public double? Latitude { get; set; }

        [Required(ErrorMessage = "Please select a location on the map.")]
        [Range(-180, 180, ErrorMessage = "Invalid longitude.")]
        public double? Longitude { get; set; }
    }
}
