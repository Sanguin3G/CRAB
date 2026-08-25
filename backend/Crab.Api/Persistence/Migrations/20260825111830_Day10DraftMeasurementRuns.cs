using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crab.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Day10DraftMeasurementRuns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "draft_measurement_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BenchmarkVersion = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ParticipantLabel = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ParticipantAlias = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ParticipantType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CaptureMethod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    StandardWordsPerMinute = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    PublishedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_draft_measurement_runs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "draft_scenario_measurements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScenarioId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ManualTimingJson = table.Column<string>(type: "text", nullable: true),
                    CrabTimingJson = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_draft_scenario_measurements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_draft_scenario_measurements_draft_measurement_runs_RunId",
                        column: x => x.RunId,
                        principalTable: "draft_measurement_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_draft_measurement_runs_BenchmarkVersion_CreatedAtUtc",
                table: "draft_measurement_runs",
                columns: new[] { "BenchmarkVersion", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_draft_scenario_measurements_RunId_ScenarioId",
                table: "draft_scenario_measurements",
                columns: new[] { "RunId", "ScenarioId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "draft_scenario_measurements");

            migrationBuilder.DropTable(
                name: "draft_measurement_runs");
        }
    }
}
