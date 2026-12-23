
using System.ComponentModel.DataAnnotations;
using AquaDetect.Models;
using Xunit;

namespace AquaDetect.Tests
{
    public class UnitTest1
    {
        private Report CreateValidReport()
        {
            return new Report
            {
                Description = "Water leakage near the main road",
                Location = "Main Boulevard",
                Severity = "High",
                UserId = "test-user-123"
            };
        }

        private IList<ValidationResult> ValidateReport(Report report)
        {
            var results = new List<ValidationResult>();

            var context = new ValidationContext(report);

            Validator.TryValidateObject(
                report,
                context,
                results,
                validateAllProperties: true
            );

            return results;
        }

        [Fact]
        public void Report_WithValidData_ShouldPassValidation()
        {
            var report = CreateValidReport();

            var results = ValidateReport(report);

            Assert.Empty(results);
        }

        [Fact]
        public void Report_WithEmptyDescription_ShouldFailValidation()
        {
            var report = CreateValidReport();
            report.Description = "";

            var results = ValidateReport(report);

            Assert.Contains(results,
                r => r.MemberNames.Contains(nameof(Report.Description)));
        }

        [Fact]
        public void Report_WithEmptyLocation_ShouldFailValidation()
        {
            var report = CreateValidReport();
            report.Location = "";

            var results = ValidateReport(report);

            Assert.Contains(results,
                r => r.MemberNames.Contains(nameof(Report.Location)));
        }

        [Fact]
        public void Report_WithEmptySeverity_ShouldFailValidation()
        {
            var report = CreateValidReport();
            report.Severity = "";

            var results = ValidateReport(report);

            Assert.Contains(results,
                r => r.MemberNames.Contains(nameof(Report.Severity)));
        }
    }
}
