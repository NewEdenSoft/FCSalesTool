using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FCSalesTool.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStoreChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "StoreChecks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Store = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    CheckedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CheckedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoreChecks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StoreChecks_AspNetUsers_CheckedBy",
                        column: x => x.CheckedBy,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StoreChecks_CheckedBy",
                table: "StoreChecks",
                column: "CheckedBy");

            migrationBuilder.CreateIndex(
                name: "IX_StoreChecks_Store_CheckedAt",
                table: "StoreChecks",
                columns: new[] { "Store", "CheckedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StoreChecks");
        }
    }
}
