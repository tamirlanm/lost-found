using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LostAndFound.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SavedSearchAlerts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SavedSearches",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: true),
                    Places = table.Column<string[]>(type: "text[]", nullable: false),
                    Query = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    BrowserNotifications = table.Column<bool>(type: "boolean", nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Deleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedSearches", x => new { x.UserId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "SavedSearchNotifications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SearchId = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SearchName = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    ItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    BrowserNotifications = table.Column<bool>(type: "boolean", nullable: false),
                    Read = table.Column<bool>(type: "boolean", nullable: false),
                    SeenInSearch = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SavedSearchNotifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SavedSearchNotifications_found_items_ItemId",
                        column: x => x.ItemId,
                        principalTable: "found_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearches_Category",
                table: "SavedSearches",
                column: "Category",
                filter: "\"Enabled\" AND NOT \"Deleted\"");

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearchNotifications_ItemId",
                table: "SavedSearchNotifications",
                column: "ItemId");

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearchNotifications_UserId_CreatedAt",
                table: "SavedSearchNotifications",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_SavedSearchNotifications_UserId_SearchId_ItemId",
                table: "SavedSearchNotifications",
                columns: new[] { "UserId", "SearchId", "ItemId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SavedSearches");

            migrationBuilder.DropTable(
                name: "SavedSearchNotifications");
        }
    }
}
