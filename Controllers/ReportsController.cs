
using AquaDetect.Data;
using AquaDetect.Interfaces;
using AquaDetect.Models;
using AquaDetect.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AquaDetect.Controllers
{
    [Authorize(Roles = "Reporter")]
    public class ReportsController : Controller
    {
        private readonly IReportRepository _reportRepository;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _environment;

        public ReportsController(
            IReportRepository reportRepository,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment environment)
        {
            _reportRepository = reportRepository;
            _userManager = userManager;
            _environment = environment;
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ReportCreateViewModel model)
        {
            // Validate form fields
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Ensure map coordinates are provided
            if (!model.Latitude.HasValue || !model.Longitude.HasValue)
            {
                ModelState.AddModelError(
                    "",
                    "Please select a location on the map.");

                return View(model);
            }

            // Get logged-in reporter ID
            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Challenge();
            }

            string? photoPath = null;

            // Handle optional photo upload
            if (model.Photo != null && model.Photo.Length > 0)
            {
                var allowedExtensions = new[]
                {
                    ".jpg",
                    ".jpeg",
                    ".png",
                    ".webp"
                };

                var extension = Path.GetExtension(
                    model.Photo.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(
                        nameof(model.Photo),
                        "Only JPG, JPEG, PNG and WEBP images are allowed.");

                    return View(model);
                }

                // Maximum file size: 5 MB
                if (model.Photo.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(
                        nameof(model.Photo),
                        "Image size cannot exceed 5 MB.");

                    return View(model);
                }

                // Select upload directory
                var uploadsRoot = _environment.IsDevelopment()
                    ? Path.Combine(_environment.WebRootPath!, "uploads")
                    : Path.Combine(
                        Environment.GetEnvironmentVariable("HOME")
                            ?? _environment.ContentRootPath,
                        "data",
                        "uploads");

                var uploadsFolder = Path.Combine(
                    uploadsRoot,
                    "reports");

                Directory.CreateDirectory(uploadsFolder);

                // Generate a unique filename
                var uniqueFileName =
                    Guid.NewGuid().ToString("N") + extension;

                var filePath = Path.Combine(
                    uploadsFolder,
                    uniqueFileName);

                using (var stream = new FileStream(
                    filePath,
                    FileMode.Create))
                {
                    await model.Photo.CopyToAsync(stream);
                }

                // Store relative URL in database
                photoPath = "/uploads/reports/" + uniqueFileName;
            }

            // Find existing reports within 100 metres
            var nearbyReports = await _reportRepository
                .GetNearbyReportsAsync(
                    model.Latitude.Value,
                    model.Longitude.Value,
                    100);

            // Find the closest existing report
            var closestReport = nearbyReports
                .OrderBy(r => GetDistanceInMeters(
                    model.Latitude.Value,
                    model.Longitude.Value,
                    r.Latitude!.Value,
                    r.Longitude!.Value))
                .FirstOrDefault();

            // Create new report
            var report = new Report
            {
                ReportCode = "AD-" +
                    Guid.NewGuid().ToString("N")[..8].ToUpper(),

                Description = model.Description,
                Location = model.Location,
                Severity = model.Severity,

                Status = "Pending",
                DuplicateCount = 0,
                CreatedAt = DateTime.Now,

                UserId = userId,
                PhotoPath = photoPath,

                Latitude = model.Latitude.Value,
                Longitude = model.Longitude.Value,

                // Duplicate review information
                PotentialDuplicateOfReportId = closestReport?.Id,
                OriginalReportId = null,

                DuplicateReviewStatus = closestReport != null
                    ? "Pending"
                    : "None"
            };

            // Save new report
            await _reportRepository.AddAsync(report);

            // Display confirmation message
            if (closestReport != null)
            {
                TempData["Success"] =
                    $"Your report was submitted. A potential duplicate of report {closestReport.ReportCode} was detected and sent for Admin review.";
            }
            else
            {
                TempData["Success"] =
                    "Your leakage report has been submitted successfully.";
            }

            return RedirectToAction("Reporter", "Dashboard");
        }

        // Calculate geographical distance using Haversine formula
        private static double GetDistanceInMeters(
            double latitude1,
            double longitude1,
            double latitude2,
            double longitude2)
        {
            const double earthRadius = 6371000;

            double lat1 = latitude1 * Math.PI / 180;
            double lat2 = latitude2 * Math.PI / 180;

            double deltaLat =
                (latitude2 - latitude1) * Math.PI / 180;

            double deltaLon =
                (longitude2 - longitude1) * Math.PI / 180;

            double a =
                Math.Sin(deltaLat / 2) * Math.Sin(deltaLat / 2) +
                Math.Cos(lat1) * Math.Cos(lat2) *
                Math.Sin(deltaLon / 2) * Math.Sin(deltaLon / 2);

            double c = 2 * Math.Atan2(
                Math.Sqrt(a),
                Math.Sqrt(1 - a));

            return earthRadius * c;
        }
    }
}
