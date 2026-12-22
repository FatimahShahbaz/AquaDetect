using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AquaDetect.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReportPhotoPath : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PhotoPath",
                table: "Reports",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PhotoPath",
                table: "Reports");
        }
    }
}
