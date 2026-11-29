using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FCSalesTool.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSales : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EventTags",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TypicalMonth = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EventTags", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    StartsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    StartIsApproximate = table.Column<bool>(type: "boolean", nullable: false),
                    EndIsApproximate = table.Column<bool>(type: "boolean", nullable: false),
                    EventTagId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceUrl = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    Notes = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sales", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Sales_EventTags_EventTagId",
                        column: x => x.EventTagId,
                        principalTable: "EventTags",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SaleItems",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SaleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    Price_Amount = table.Column<decimal>(type: "numeric", nullable: false),
                    Price_Currency = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SaleItems_Products_ProductId",
                        column: x => x.ProductId,
                        principalTable: "Products",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SaleItems_Sales_SaleId",
                        column: x => x.SaleId,
                        principalTable: "Sales",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SaleItemBonusContents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ContentType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Quantity = table.Column<int>(type: "integer", nullable: false),
                    AttributeBonus = table.Column<int>(type: "integer", nullable: true),
                    DurationHours = table.Column<int>(type: "integer", nullable: true),
                    SaleItemId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SaleItemBonusContents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SaleItemBonusContents_SaleItems_SaleItemId",
                        column: x => x.SaleItemId,
                        principalTable: "SaleItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "EventTags",
                columns: new[] { "Id", "Name", "TypicalMonth" },
                values: new object[,]
                {
                    { new Guid("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a01"), "Black Friday", 11 },
                    { new Guid("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a02"), "Christmas", 12 },
                    { new Guid("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a03"), "Anniversary", 5 },
                    { new Guid("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a04"), "Summer", 7 },
                    { new Guid("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a05"), "Fanfest", null },
                    { new Guid("46a0f0bb-0d0f-4a53-9c39-5d1f3f6f8a06"), "Other", null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_EventTags_Name",
                table: "EventTags",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SaleItemBonusContents_SaleItemId",
                table: "SaleItemBonusContents",
                column: "SaleItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleItems_ProductId",
                table: "SaleItems",
                column: "ProductId");

            migrationBuilder.CreateIndex(
                name: "IX_SaleItems_SaleId",
                table: "SaleItems",
                column: "SaleId");

            // Both written by hand: EF Core can't index a column of a complex type (see AppDbContext).
            // Keep them if this migration is generated again.
            migrationBuilder.CreateIndex(
                name: "IX_SaleItems_ProductId_Price_Currency",
                table: "SaleItems",
                columns: new[] { "ProductId", "Price_Currency" });

            migrationBuilder.CreateIndex(
                name: "IX_SaleItems_SaleId_ProductId_Price_Currency",
                table: "SaleItems",
                columns: new[] { "SaleId", "ProductId", "Price_Currency" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sales_EventTagId",
                table: "Sales",
                column: "EventTagId");

            migrationBuilder.CreateIndex(
                name: "IX_Sales_StartsAt_EndsAt",
                table: "Sales",
                columns: new[] { "StartsAt", "EndsAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SaleItemBonusContents");

            migrationBuilder.DropTable(
                name: "SaleItems");

            migrationBuilder.DropTable(
                name: "Sales");

            migrationBuilder.DropTable(
                name: "EventTags");
        }
    }
}
