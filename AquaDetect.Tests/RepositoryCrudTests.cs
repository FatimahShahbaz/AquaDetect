
using AquaDetect.Data;
using AquaDetect.Models;
using AquaDetect.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AquaDetect.Tests
{
    public class RepositoryCrudTests
    {
        private ApplicationDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        private Report CreateReport()
        {
            return new Report
            {
                Description = "Water leakage near main road",
                Location = "Main Boulevard",
                Severity = "High",
                UserId = "test-user-123"
            };
        }

        [Fact]
        public async Task InsertAsync_ShouldAddReport()
        {
            using var context = CreateContext();
            var repository = new Repository<Report>(context);

            var report = CreateReport();

            await repository.InsertAsync(report);

            Assert.NotEqual(0, report.Id);
            Assert.Equal(1, await context.Reports.CountAsync());
        }

        [Fact]
        public async Task GetAllAsync_ShouldReturnAllReports()
        {
            using var context = CreateContext();

            context.Reports.AddRange(
                CreateReport(),
                CreateReport()
            );

            await context.SaveChangesAsync();

            var repository = new Repository<Report>(context);

            var reports = await repository.GetAllAsync();

            Assert.Equal(2, reports.Count());
        }

        [Fact]
        public async Task GetByIdAsync_ShouldReturnCorrectReport()
        {
            using var context = CreateContext();

            var report = CreateReport();
            context.Reports.Add(report);
            await context.SaveChangesAsync();

            var repository = new Repository<Report>(context);

            var result = await repository.GetByIdAsync(report.Id);

            Assert.NotNull(result);
            Assert.Equal(report.Id, result.Id);
            Assert.Equal(report.Description, result.Description);
        }

        [Fact]
        public async Task UpdateAsync_ShouldUpdateReport()
        {
            using var context = CreateContext();

            var report = CreateReport();
            context.Reports.Add(report);
            await context.SaveChangesAsync();

            report.Description = "Updated water leakage description";

            var repository = new Repository<Report>(context);

            var result = await repository.UpdateAsync(report);

            Assert.True(result);
            Assert.Equal(
                "Updated water leakage description",
                (await context.Reports.FindAsync(report.Id))!.Description
            );
        }

        [Fact]
        public async Task DeleteAsync_ShouldDeleteReport()
        {
            using var context = CreateContext();

            var report = CreateReport();
            context.Reports.Add(report);
            await context.SaveChangesAsync();

            var repository = new Repository<Report>(context);

            var result = await repository.DeleteAsync(report.Id);

            Assert.True(result);
            Assert.Equal(0, await context.Reports.CountAsync());
        }
    }
}
