using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KapSolb.Migrations
{
    /// <inheritdoc />
    public partial class ResidentBookingFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BookingFor",
                table: "AssistanceRequests",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Notes",
                table: "AssistanceRequests",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PatientName",
                table: "AssistanceRequests",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PatientRelationship",
                table: "AssistanceRequests",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PickupTime",
                table: "AssistanceRequests",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PrescriptionRef",
                table: "AssistanceRequests",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BookingFor",
                table: "Appointments",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "HiddenByResident",
                table: "Appointments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PatientRelationship",
                table: "Appointments",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BookingFor",
                table: "AssistanceRequests");

            migrationBuilder.DropColumn(
                name: "Notes",
                table: "AssistanceRequests");

            migrationBuilder.DropColumn(
                name: "PatientName",
                table: "AssistanceRequests");

            migrationBuilder.DropColumn(
                name: "PatientRelationship",
                table: "AssistanceRequests");

            migrationBuilder.DropColumn(
                name: "PickupTime",
                table: "AssistanceRequests");

            migrationBuilder.DropColumn(
                name: "PrescriptionRef",
                table: "AssistanceRequests");

            migrationBuilder.DropColumn(
                name: "BookingFor",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "HiddenByResident",
                table: "Appointments");

            migrationBuilder.DropColumn(
                name: "PatientRelationship",
                table: "Appointments");
        }
    }
}
