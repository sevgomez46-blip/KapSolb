using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KapSolb.Migrations
{
    public partial class AddAssistanceRequestDetails : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AccountBarangayHealthId",
                table: "AssistanceRequests",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PatientType",
                table: "AssistanceRequests",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PickupTimeSlot",
                table: "AssistanceRequests",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Relationship",
                table: "AssistanceRequests",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccountBarangayHealthId",
                table: "AssistanceRequests");

            migrationBuilder.DropColumn(
                name: "PatientType",
                table: "AssistanceRequests");

            migrationBuilder.DropColumn(
                name: "PickupTimeSlot",
                table: "AssistanceRequests");

            migrationBuilder.DropColumn(
                name: "Relationship",
                table: "AssistanceRequests");
        }
    }
}