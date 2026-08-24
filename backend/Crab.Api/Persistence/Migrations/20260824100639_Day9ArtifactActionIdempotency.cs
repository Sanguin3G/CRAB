using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crab.Api.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class Day9ArtifactActionIdempotency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ArtifactId",
                table: "rm_reminders",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ConversationId",
                table: "rm_reminders",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE rm_reminders
                SET "ArtifactId" = "Id",
                    "ConversationId" = '00000000-0000-0000-0000-000000000000';
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "ArtifactId",
                table: "rm_reminders",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "ConversationId",
                table: "rm_reminders",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "approved_email_actions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConversationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ArtifactId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SentAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_approved_email_actions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_rm_reminders_OwnerId_ConversationId_ArtifactId",
                table: "rm_reminders",
                columns: new[] { "OwnerId", "ConversationId", "ArtifactId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_approved_email_actions_ConversationId_ArtifactId",
                table: "approved_email_actions",
                columns: new[] { "ConversationId", "ArtifactId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "approved_email_actions");

            migrationBuilder.DropIndex(
                name: "IX_rm_reminders_OwnerId_ConversationId_ArtifactId",
                table: "rm_reminders");

            migrationBuilder.DropColumn(
                name: "ArtifactId",
                table: "rm_reminders");

            migrationBuilder.DropColumn(
                name: "ConversationId",
                table: "rm_reminders");
        }
    }
}
