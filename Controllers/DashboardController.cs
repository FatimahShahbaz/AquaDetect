
using AquaDetect.Data;
using AquaDetect.Interfaces;
using AquaDetect.Models;
using AquaDetect.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AquaDetect.Controllers
{
    public class DashboardController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IReportRepository _reportRepository;
        private readonly INotificationRepository _notificationRepository;

        public DashboardController(
            UserManager<ApplicationUser> userManager,
            IReportRepository reportRepository,
            INotificationRepository notificationRepository)
        {
            _userManager = userManager;
            _reportRepository = reportRepository;
            _notificationRepository = notificationRepository;
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Admin()
        {
            var reports = (await _reportRepository.GetAllAsync())
                .OrderByDescending(r => r.CreatedAt)
                .ToList();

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
        public async Task<IActionResult> Reporter()
        {
            var userId = _userManager.GetUserId(User);

            var reports = (await _reportRepository.GetByUserIdAsync(userId!))
                .ToList();

            var viewModel = new ReporterDashboardViewModel
            {
                TotalReports = reports.Count,
                PendingReports = reports.Count(r => r.Status == "Pending"),
                InProgressReports = reports.Count(r => r.Status == "In Progress"),
                ResolvedReports = reports.Count(r => r.Status == "Resolved"),
                Reports = reports
            };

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

            if (!updated)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Could not update report."
                });
            }

            await _notificationRepository.AddAsync(new Notification
            {
                UserId = report.UserId,
                ReportId = report.Id,
                Message = $"Your report {report.ReportCode} status has been changed to {status}.",
                IsRead = false,
                CreatedAt = DateTime.Now
            });

            return Json(new
            {
                success = true,
                status = report.Status,
                message = "Report status updated successfully."
            });
        }
    }
}
