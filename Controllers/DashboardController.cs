using Microsoft.Extensions.Caching.Memory;
using AquaDetect.Data;
using AquaDetect.Interfaces;
using AquaDetect.Models;
using AquaDetect.ViewModels;
using AquaDetect.Hubs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace AquaDetect.Controllers
{
    public class DashboardController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IReportRepository _reportRepository;
        private readonly INotificationRepository _notificationRepository;
        private readonly IHubContext<NotificationHub> _hubContext;
        private readonly IMemoryCache _memoryCache;

        public DashboardController(
            UserManager<ApplicationUser> userManager,
            IReportRepository reportRepository,
            INotificationRepository notificationRepository,
            IHubContext<NotificationHub> hubContext, IMemoryCache memoryCache)
        {
            _userManager = userManager;
            _reportRepository = reportRepository;
            _notificationRepository = notificationRepository;
            _hubContext = hubContext;
            _memoryCache = memoryCache;
        }


        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Admin()
        {
            // Check whether reports already exist in cache
            if (!_memoryCache.TryGetValue("AdminReports", out List<Report>? reports)
                || reports == null)
            {
                // Cache miss: fetch reports from database
                reports = (await _reportRepository.GetAllAsync())
                    .OrderByDescending(r => r.CreatedAt)
                    .ToList();

                // Store reports in cache for 2 minutes
                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(2));

                _memoryCache.Set("AdminReports", reports, cacheOptions);
                Console.WriteLine("CACHE MISS: Fetching reports from database...");
            }
            else
            {
                Console.WriteLine("CACHE HIT: Using cached reports!");
            }

            var viewModel = new AdminDashboardViewModel
            {
                OpenReports = reports.Count(r => r.Status != "Resolved"),
                CriticalReports = reports.Count(r => r.Severity == "Critical"),
                DuplicatesToReview = reports.Count(r => r.DuplicateCount > 0),
                ResolvedReports = reports.Count(r => r.Status == "Resolved"),
                Reports = reports
            };

            return View(viewModel);
        }


        [Authorize(Roles = "Reporter")]
        public async Task<IActionResult> Reporter(string? status)
        {
            var userId = _userManager.GetUserId(User);

            // Remember the selected status in Session
            string[] allowedStatuses =
            {
                "All",
                "Pending",
                "In Progress",
                "Resolved"
            };

            if (!string.IsNullOrEmpty(status) &&
                allowedStatuses.Contains(status))
            {
                HttpContext.Session.SetString("ReportStatusFilter", status);
            }

            // Retrieve the previously selected status
            string selectedStatus = HttpContext.Session
                .GetString("ReportStatusFilter") ?? "All";

            var reports = (await _reportRepository.GetByUserIdAsync(userId!))
                .OrderByDescending(r => r.CreatedAt)
                .ToList();

            var viewModel = new ReporterDashboardViewModel
            {
                TotalReports = reports.Count,
                PendingReports = reports.Count(r => r.Status == "Pending"),
                InProgressReports = reports.Count(r => r.Status == "In Progress"),
                ResolvedReports = reports.Count(r => r.Status == "Resolved"),

                Reports = selectedStatus == "All"
                    ? reports
                    : reports.Where(r => r.Status == selectedStatus).ToList()
            };

            ViewBag.SelectedStatus = selectedStatus;

            return View(viewModel);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            string[] allowedStatuses =
            {
                "Pending",
                "In Progress",
                "Resolved"
            };

            if (!allowedStatuses.Contains(status))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid status."
                });
            }

            var report = await _reportRepository.GetByIdAsync(id);

            if (report == null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Report not found."
                });
            }

            report.Status = status;

            var updated = await _reportRepository.UpdateAsync(report);
            if (updated)
            {
                _memoryCache.Remove("AdminReports");
            }

            if (!updated)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Could not update report."
                });
            }

            // Create notification message
            string notificationMessage =
                $"Your report {report.ReportCode} status has been changed to {status}.";

            // Save notification in database
            await _notificationRepository.AddAsync(new Notification
            {
                UserId = report.UserId,
                ReportId = report.Id,
                Message = notificationMessage,
                IsRead = false,
                CreatedAt = DateTime.Now
            });

            // Send real-time notification to the specific Reporter
            await _hubContext.Clients.User(report.UserId)
                .SendAsync("ReceiveNotification", notificationMessage);

            return Json(new
            {
                success = true,
                status = report.Status,
                message = "Report status updated successfully."
            });
        }
    }
}
