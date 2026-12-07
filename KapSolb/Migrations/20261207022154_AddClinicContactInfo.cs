using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KapSolb.Migrations
{
    /// <inheritdoc />
    public partial class AddClinicContactInfo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ContactNumber",
                table: "ClinicSettings",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmergencyNumber",
                table: "ClinicSettings",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OperatingHours",
                table: "ClinicSettings",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ContactNumber",
                table: "ClinicSettings");

            migrationBuilder.DropColumn(
                name: "EmergencyNumber",
                table: "ClinicSettings");

            migrationBuilder.DropColumn(
                name: "OperatingHours",
                table: "ClinicSettings");
        }
    }
}
