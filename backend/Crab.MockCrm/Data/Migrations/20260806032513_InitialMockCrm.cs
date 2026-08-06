using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Crab.MockCrm.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialMockCrm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Customers",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    FullName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Segment = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    MaskedEmail = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    MaskedPhone = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    AssignedRmId = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Customers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProductHoldings",
                columns: table => new
                {
                    Id = table.Column<string>(type: "TEXT", nullable: false),
                    CustomerId = table.Column<string>(type: "TEXT", nullable: false),
                    ProductCode = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    ProductName = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    ProductType = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    MaturityDate = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductHoldings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductHoldings_Customers_CustomerId",
                        column: x => x.CustomerId,
                        principalTable: "Customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Customers_FullName",
                table: "Customers",
                column: "FullName");

            migrationBuilder.CreateIndex(
                name: "IX_ProductHoldings_CustomerId",
                table: "ProductHoldings",
                column: "CustomerId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductHoldings_MaturityDate",
                table: "ProductHoldings",
                column: "MaturityDate");

            migrationBuilder.CreateIndex(
                name: "IX_ProductHoldings_Status",
                table: "ProductHoldings",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductHoldings");

            migrationBuilder.DropTable(
                name: "Customers");
        }
    }
}
