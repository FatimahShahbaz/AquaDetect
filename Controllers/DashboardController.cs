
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
            IHubContext<NotificationHub> hubContext,
            IMemoryCache memoryCache)
        {
            _userManager = userManager;
            _reportRepository = reportRepository;
            _notificationRepository = notificationRepository;
            _hubContext = hubContext;
            _memoryCache = memoryCache;
        }

        // ADMIN DASHBOARD
        [Authorize(Roles = "Admin")]

        public async Task<IActionResult> Admin(string? searchTerm,string? selectedSeverity,string? selectedStatus,int page = 1)
        {
            List<Report>? reports;

            if (!_memoryCache.TryGetValue("AdminReports", out reports) || reports == null)
            {
                reports = (await _reportRepository.GetAllAsync())
                    .OrderByDescending(r => r.CreatedAt)
                    .ToList();

                var cacheOptions = new MemoryCacheEntryOptions()
                    .SetAbsoluteExpiration(TimeSpan.FromMinutes(2));

                _memoryCache.Set("AdminReports", reports, cacheOptions);
            }

            // Keep pending duplicate reports separate
            var potentialDuplicates = reports
                .Where(r => r.DuplicateReviewStatus == "Pending")
                .ToList();

            // Exclude confirmed duplicates from the main reports table
            var mainReports = reports
                .Where(r => r.DuplicateReviewStatus != "Confirmed")
                .ToList();

            // Dashboard statistics use all main reports, not just filtered ones
            var openReports = mainReports.Count(r => r.Status != "Resolved");
            var criticalReports = mainReports.Count(r => r.Severity == "Critical");
            var resolvedReports = mainReports.Count(r => r.Status == "Resolved");

            // Search by report code, description, or location
            var filteredReports = mainReports.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                filteredReports = filteredReports.Where(r =>
                    r.ReportCode.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    r.Description.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    r.Location.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));
            }

            // Filter by severity
            if (!string.IsNullOrWhiteSpace(selectedSeverity) &&
                selectedSeverity != "All")
            {
                filteredReports = filteredReports.Where(r =>
                    r.Severity == selectedSeverity);
            }

            // Filter by status
            if (!string.IsNullOrWhiteSpace(selectedStatus) &&
                selectedStatus != "All")
            {
                filteredReports = filteredReports.Where(r =>
                    r.Status == selectedStatus);
            }

            // Count results before pagination
            var totalFilteredReports = filteredReports.Count();

            // Pagination
            const int pageSize = 10;

            var totalPages = (int)Math.Ceiling(
                totalFilteredReports / (double)pageSize);

            totalPages = Math.Max(totalPages, 1);

            page = Math.Clamp(page, 1, totalPages);

            var paginatedReports = filteredReports
                .OrderByDescending(r => r.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var viewModel = new AdminDashboardViewModel
            {
                OpenReports = openReports,
                CriticalReports = criticalReports,
                DuplicatesToReview = potentialDuplicates.Count,
                ResolvedReports = resolvedReports,

                Reports = paginatedReports,
                PotentialDuplicateReports = potentialDuplicates,

                SearchTerm = searchTerm,
                SelectedSeverity = selectedSeverity ?? "All",
                SelectedStatus = selectedStatus ?? "All",

                CurrentPage = page,
                TotalPages = totalPages,
                PageSize = pageSize,
                TotalFilteredReports = totalFilteredReports
            };

            return View(viewModel);
        }


        // REPORTER DASHBOARD
        [Authorize(Roles = "Reporter")]
        public async Task<IActionResult> Reporter(string? status)
        {
            var userId = _userManager.GetUserId(User);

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
                HttpContext.Session.SetString(
                    "ReportStatusFilter", status);
            }

            string selectedStatus = HttpContext.Session
                .GetString("ReportStatusFilter") ?? "All";

            var reports = (await _reportRepository.GetByUserIdAsync(userId!))
                .OrderByDescending(r => r.CreatedAt)
                .ToList();
            var allReports = await _reportRepository.GetAllAsync();

            ViewBag.OriginalReportCodes = allReports
                .ToDictionary(r => r.Id, r => r.ReportCode);
            var viewModel = new ReporterDashboardViewModel
            {
                TotalReports = reports.Count,

                PendingReports = reports.Count(
                    r => r.Status == "Pending"),

                InProgressReports = reports.Count(
                    r => r.Status == "In Progress"),

                ResolvedReports = reports.Count(
                    r => r.Status == "Resolved"),

                Reports = selectedStatus == "All"
                    ? reports
                    : reports.Where(
                        r => r.Status == selectedStatus).ToList()
            };

            ViewBag.SelectedStatus = selectedStatus;

            return View(viewModel);
        }

        // UPDATE REPORT STATUS
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(
            int id, string status)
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

            if (!updated)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Could not update report."
                });
            }

            _memoryCache.Remove("AdminReports");

            string notificationMessage =
                $"Your report {report.ReportCode} status has been changed to {status}.";

            await _notificationRepository.AddAsync(new Notification
            {
                UserId = report.UserId,
                ReportId = report.Id,
                Message = notificationMessage,
                IsRead = false,
                CreatedAt = DateTime.Now
            });

            await _hubContext.Clients.User(report.UserId)
                .SendAsync("ReceiveNotification", notificationMessage);

            return Json(new
            {
                success = true,
                status = report.Status,
                message = "Report status updated successfully."
            });
        }
        // VIEW REPORT DETAILS
        [Authorize(Roles = "Admin,Reporter")]
        public async Task<IActionResult> Details(int id)
        {
            var report = await _reportRepository.GetByIdAsync(id);

            if (report == null)
            {
                return NotFound();
            }

            // Reporters can only view their own reports.
            // Admins can view every report.
            if (User.IsInRole("Reporter"))
            {
                var currentUserId = _userManager.GetUserId(User);

                if (report.UserId != currentUserId)
                {
                    return Forbid();
                }
            }

            // Get the related report for duplicate information.
            int? relatedReportId =
                report.OriginalReportId ??
                report.PotentialDuplicateOfReportId;

            if (relatedReportId.HasValue)
            {
                ViewBag.RelatedReport =
                    await _reportRepository.GetByIdAsync(
                        relatedReportId.Value);
            }

            return View(report);
        }
        // CONFIRM A POTENTIAL DUPLICATE
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmDuplicate(int id)
        {
            var duplicateReport =
                await _reportRepository.GetByIdAsync(id);

            if (duplicateReport == null)
            {
                return NotFound("Report not found.");
            }

            if (duplicateReport.DuplicateReviewStatus != "Pending" ||
                !duplicateReport.PotentialDuplicateOfReportId.HasValue)
            {
                return BadRequest(
                    "This duplicate suggestion is no longer pending.");
            }

            var originalReport = await _reportRepository.GetByIdAsync(
                duplicateReport.PotentialDuplicateOfReportId.Value);

            if (originalReport == null ||
                originalReport.Id == duplicateReport.Id)
            {
                return BadRequest(
                    "Original report not found or invalid.");
            }

            // Link duplicate to original
            duplicateReport.OriginalReportId = originalReport.Id;
            duplicateReport.DuplicateReviewStatus = "Confirmed";

            // Increase original report's duplicate count
            originalReport.DuplicateCount++;

            var originalUpdated =
                await _reportRepository.UpdateAsync(originalReport);

            var duplicateUpdated =
                await _reportRepository.UpdateAsync(duplicateReport);

            if (!originalUpdated || !duplicateUpdated)
            {
                _memoryCache.Remove("AdminReports");

                return BadRequest(
                    "Could not complete duplicate confirmation.");
            }

            string message =
                $"Your report {duplicateReport.ReportCode} was confirmed as a duplicate of {originalReport.ReportCode}.";

            await _notificationRepository.AddAsync(new Notification
            {
                UserId = duplicateReport.UserId,
                ReportId = duplicateReport.Id,
                Message = message,
                IsRead = false,
                CreatedAt = DateTime.Now
            });

            await _hubContext.Clients.User(duplicateReport.UserId)
                .SendAsync("ReceiveNotification", message);

            _memoryCache.Remove("AdminReports");

            TempData["Success"] =
                "Duplicate report confirmed successfully.";

            return RedirectToAction("Admin");
        }

        // REJECT A POTENTIAL DUPLICATE
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectDuplicate(int id)
        {
            var duplicateReport =
                await _reportRepository.GetByIdAsync(id);

            if (duplicateReport == null)
            {
                return NotFound("Report not found.");
            }

            if (duplicateReport.DuplicateReviewStatus != "Pending")
            {
                return BadRequest(
                    "This duplicate suggestion is no longer pending.");
            }

            // Keep both reports independent
            duplicateReport.OriginalReportId = null;
            duplicateReport.DuplicateReviewStatus = "Rejected";

            var updated =
                await _reportRepository.UpdateAsync(duplicateReport);

            if (!updated)
            {
                return BadRequest(
                    "Could not reject duplicate suggestion.");
            }

            string message =
                $"Your report {duplicateReport.ReportCode} was reviewed and was not considered a duplicate.";

            await _notificationRepository.AddAsync(new Notification
            {
                UserId = duplicateReport.UserId,
                ReportId = duplicateReport.Id,
                Message = message,
                IsRead = false,
                CreatedAt = DateTime.Now
            });

            await _hubContext.Clients.User(duplicateReport.UserId)
                .SendAsync("ReceiveNotification", message);

            _memoryCache.Remove("AdminReports");

            TempData["Success"] =
                "Duplicate suggestion rejected successfully.";

            return RedirectToAction("Admin");
        }
    }
}
