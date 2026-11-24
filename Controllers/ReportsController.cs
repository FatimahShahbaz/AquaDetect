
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

        public ReportsController(
            IReportRepository reportRepository,
            UserManager<ApplicationUser> userManager)
        {
            _reportRepository = reportRepository;
            _userManager = userManager;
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
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = _userManager.GetUserId(User);

            if (userId == null)
            {
                return Challenge();
            }

            var report = new Report
            {
                ReportCode = "AD-" + Guid.NewGuid().ToString("N")[..8].ToUpper(),
                Description = model.Description,
                Location = model.Location,
                Severity = model.Severity,
                Status = "Pending",
                DuplicateCount = 0,
                CreatedAt = DateTime.Now,
                UserId = userId
            };

            await _reportRepository.AddAsync(report);

            TempData["Success"] = "Your leakage report has been submitted successfully.";

            return RedirectToAction("Reporter", "Dashboard");
        }
    }
}
