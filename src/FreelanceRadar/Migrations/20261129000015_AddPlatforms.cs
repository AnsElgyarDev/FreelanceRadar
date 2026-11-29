using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FreelanceRadar.Migrations
{
    /// <inheritdoc />
    public partial class AddPlatforms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Platforms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IntegrationStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    IsOfficialIntegrationAvailable = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Platforms", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "UserPlatformConnections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlatformId = table.Column<int>(type: "int", nullable: false),
                    ConnectionMethod = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ConnectionStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ExternalAccountReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastSyncAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserPlatformConnections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserPlatformConnections_Platforms_PlatformId",
                        column: x => x.PlatformId,
                        principalTable: "Platforms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UserPlatformConnections_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Platforms",
                columns: new[] { "Id", "Description", "DisplayName", "IntegrationStatus", "IsEnabled", "IsOfficialIntegrationAvailable", "LogoUrl", "Name", "Slug" },
                values: new object[,]
                {
                    { 1, null, "Freelancer.com", "Unsupported", true, false, null, "Freelancer", "freelancer" },
                    { 2, null, "Upwork", "Unsupported", true, false, null, "Upwork", "upwork" },
                    { 3, null, "Mostaql", "Unsupported", true, false, null, "Mostaql", "mostaql" },
                    { 4, null, "Nafezly", "Unsupported", true, false, null, "Nafezly", "nafezly" },
                    { 5, "Predefined services and project marketplace.", "Khamsat", "Unsupported", true, false, null, "Khamsat", "khamsat" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Platforms_Name",
                table: "Platforms",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Platforms_Slug",
                table: "Platforms",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserPlatformConnections_PlatformId",
                table: "UserPlatformConnections",
                column: "PlatformId");

            migrationBuilder.CreateIndex(
                name: "IX_UserPlatformConnections_UserId_PlatformId",
                table: "UserPlatformConnections",
                columns: new[] { "UserId", "PlatformId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserPlatformConnections");

            migrationBuilder.DropTable(
                name: "Platforms");
        }
    }
}
