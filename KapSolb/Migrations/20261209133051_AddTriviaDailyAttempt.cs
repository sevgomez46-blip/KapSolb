using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KapSolb.Migrations
{
    /// <inheritdoc />
    public partial class AddTriviaDailyAttempt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TriviaDailyAttempts",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    PlayDay = table.Column<DateTime>(type: "date", nullable: false),
                    QuestionIdsJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AnswersJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Score = table.Column<int>(type: "int", nullable: false),
                    IsFinished = table.Column<bool>(type: "bit", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TriviaDailyAttempts", x => new { x.UserId, x.PlayDay });
                    table.ForeignKey(
                        name: "FK_TriviaDailyAttempts_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TriviaDailyAttempts");
        }
    }
}
