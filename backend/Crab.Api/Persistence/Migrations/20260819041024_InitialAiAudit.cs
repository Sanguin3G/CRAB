using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crab.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialAiAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ai_audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Provider = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    ModelProfile = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    ModelId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ToolName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    DurationMs = table.Column<long>(type: "bigint", nullable: true),
                    Success = table.Column<bool>(type: "boolean", nullable: false),
                    ErrorType = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    InputTokens = table.Column<int>(type: "integer", nullable: true),
                    OutputTokens = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ai_audit_events", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ai_audit_events_ConversationId",
                table: "ai_audit_events",
                column: "ConversationId");

            migrationBuilder.CreateIndex(
                name: "IX_ai_audit_events_OccurredAtUtc",
                table: "ai_audit_events",
                column: "OccurredAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ai_audit_events");
        }
    }
}
