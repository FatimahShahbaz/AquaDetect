
using AquaDetect.Data;
using AquaDetect.Models;
using AquaDetect.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace AquaDetect.Tests
{
    public class ReportRepositoryTests
    {
        private ApplicationDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task GetNearbyReportsAsync_ShouldReturnReportsWithinRadius()
        {
            using var context = CreateContext();

            context.Reports.AddRange(
                new Report
                {
                    Description = "Nearby leakage",
                    Location = "Main Road",
                    Severity = "High",
                    Latitude = 31.5204,
                    Longitude = 74.3587
                },
                new Report
                {
                    Description = "Faraway leakage",
                    Location = "Another City",
                    Severity = "Low",
                    Latitude = 33.6844,
                    Longitude = 73.0479
                }
            );

            await context.SaveChangesAsync();

            var repository = new ReportRepository(context);

            var results = await repository.GetNearbyReportsAsync(
                31.5204,
                74.3587,
                100
            );

            Assert.Single(results);
            Assert.Equal("Nearby leakage", results[0].Description);
        }

        [Fact]
        public async Task GetNearbyReportsAsync_ShouldExcludeReportsWithoutCoordinates()
        {
            using var context = CreateContext();

            context.Reports.AddRange(
                new Report
                {
                    Description = "Report with coordinates",
                    Location = "Main Road",
                    Severity = "High",
                    Latitude = 31.5204,
                    Longitude = 74.3587
                },
                new Report
                {
                    Description = "Report without coordinates",
                    Location = "Unknown",
                    Severity = "Low",
                    Latitude = null,
                    Longitude = null
                }
            );

            await context.SaveChangesAsync();

            var repository = new ReportRepository(context);

            var results = await repository.GetNearbyReportsAsync(
                31.5204,
                74.3587,
                100
            );

            Assert.Single(results);
            Assert.Equal("Report with coordinates", results[0].Description);
        }

        [Fact]
        public async Task GetNearbyReportsAsync_ShouldReturnEmptyListWhenNoReportsAreNearby()
        {
            using var context = CreateContext();

            var repository = new ReportRepository(context);

            var results = await repository.GetNearbyReportsAsync(
                31.5204,
                74.3587,
                100
            );

            Assert.Empty(results);
        }
    }
}
