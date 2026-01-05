using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Inventory_Management.Data.Migrations
{
    public partial class AddLastUpdateEntity : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LAST_UPDATE",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                              .Annotation("SqlServer:Identity", "1, 1"),
                    Entity = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LastUpdated = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AdminID = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LAST_UPDATE", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LAST_UPDATE_ADMIN_AdminID",
                        column: x => x.AdminID,
                        principalTable: "ADMIN",
                        principalColumn: "AdminID",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LAST_UPDATE_Entity",
                table: "LAST_UPDATE",
                column: "Entity",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LAST_UPDATE_AdminID",
                table: "LAST_UPDATE",
                column: "AdminID");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LAST_UPDATE");
        }
    }
}