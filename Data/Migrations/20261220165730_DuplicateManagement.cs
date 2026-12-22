using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AquaDetect.Data.Migrations
{
    /// <inheritdoc />
    public partial class DuplicateManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DuplicateReviewStatus",
                table: "Reports",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "OriginalReportId",
                table: "Reports",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PotentialDuplicateOfReportId",
                table: "Reports",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DuplicateReviewStatus",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "OriginalReportId",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "PotentialDuplicateOfReportId",
                table: "Reports");
        }
    }
}
