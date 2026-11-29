using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace FreelanceRadar.Migrations
{
    /// <inheritdoc />
    public partial class AddOpportunities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Clients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PlatformId = table.Column<int>(type: "int", nullable: true),
                    ExternalClientId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProfileUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Rating = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: true),
                    TotalProjectsPosted = table.Column<int>(type: "int", nullable: true),
                    TotalProjectsHired = table.Column<int>(type: "int", nullable: true),
                    HiringRate = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    PaymentVerified = table.Column<bool>(type: "bit", nullable: true),
                    TotalReviews = table.Column<int>(type: "int", nullable: true),
                    Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clients", x => x.Id);
                    table.CheckConstraint("CK_Clients_HiringRate", "[HiringRate] IS NULL OR ([HiringRate] >= 0 AND [HiringRate] <= 100)");
                    table.CheckConstraint("CK_Clients_Rating", "[Rating] IS NULL OR ([Rating] >= 0 AND [Rating] <= 5)");
                    table.ForeignKey(
                        name: "FK_Clients_Platforms_PlatformId",
                        column: x => x.PlatformId,
                        principalTable: "Platforms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Opportunities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExternalOpportunityId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PlatformId = table.Column<int>(type: "int", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: false),
                    ProjectUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    BudgetType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    BudgetMin = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    BudgetMax = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    Currency = table.Column<string>(type: "char(3)", unicode: false, fixedLength: true, maxLength: 3, nullable: true),
                    ExperienceLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    CategoryId = table.Column<int>(type: "int", nullable: true),
                    ClientId = table.Column<int>(type: "int", nullable: true),
                    PublishedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CollectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastUpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    DataStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Opportunities", x => x.Id);
                    table.CheckConstraint("CK_Opportunities_BudgetRange", "[BudgetMin] IS NULL OR [BudgetMax] IS NULL OR [BudgetMin] <= [BudgetMax]");
                    table.ForeignKey(
                        name: "FK_Opportunities_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Opportunities_Clients_ClientId",
                        column: x => x.ClientId,
                        principalTable: "Clients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Opportunities_Platforms_PlatformId",
                        column: x => x.PlatformId,
                        principalTable: "Platforms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OpportunitySkills",
                columns: table => new
                {
                    OpportunityId = table.Column<int>(type: "int", nullable: false),
                    SkillId = table.Column<int>(type: "int", nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    MinimumLevel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OpportunitySkills", x => new { x.OpportunityId, x.SkillId });
                    table.ForeignKey(
                        name: "FK_OpportunitySkills_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OpportunitySkills_Skills_SkillId",
                        column: x => x.SkillId,
                        principalTable: "Skills",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Clients",
                columns: new[] { "Id", "CreatedAt", "Currency", "DisplayName", "ExternalClientId", "HiringRate", "PaymentVerified", "PlatformId", "ProfileUrl", "Rating", "TotalProjectsHired", "TotalProjectsPosted", "TotalReviews", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 29, 8, 33, 24, 202, DateTimeKind.Utc).AddTicks(8096), null, "Northwind Demo", "demo-client-1", null, null, 1, null, null, null, null, null, new DateTime(2026, 11, 29, 8, 33, 24, 202, DateTimeKind.Utc).AddTicks(8100) },
                    { 2, new DateTime(2026, 11, 29, 8, 33, 24, 202, DateTimeKind.Utc).AddTicks(9963), null, "Contoso Sample", "demo-client-2", null, null, 2, null, null, null, null, null, new DateTime(2026, 11, 29, 8, 33, 24, 202, DateTimeKind.Utc).AddTicks(9965) },
                    { 3, new DateTime(2026, 11, 29, 8, 33, 24, 202, DateTimeKind.Utc).AddTicks(9977), null, "Dar Alamal Demo", "demo-client-3", null, null, 3, null, null, null, null, null, new DateTime(2026, 11, 29, 8, 33, 24, 202, DateTimeKind.Utc).AddTicks(9977) },
                    { 4, new DateTime(2026, 11, 29, 8, 33, 24, 202, DateTimeKind.Utc).AddTicks(9979), null, "Future Labs Demo", "demo-client-4", null, null, 4, null, null, null, null, null, new DateTime(2026, 11, 29, 8, 33, 24, 202, DateTimeKind.Utc).AddTicks(9979) },
                    { 5, new DateTime(2026, 11, 29, 8, 33, 24, 203, DateTimeKind.Utc).AddTicks(1), null, "Khamsat Demo", "demo-client-5", null, null, 5, null, null, null, null, null, new DateTime(2026, 11, 29, 8, 33, 24, 203, DateTimeKind.Utc).AddTicks(1) }
                });

            migrationBuilder.InsertData(
                table: "Opportunities",
                columns: new[] { "Id", "BudgetMax", "BudgetMin", "BudgetType", "CategoryId", "ClientId", "CollectedAt", "CreatedAt", "Currency", "DataStatus", "Description", "ExperienceLevel", "ExternalOpportunityId", "IsActive", "LastUpdatedAt", "PlatformId", "ProjectUrl", "PublishedAt", "SourceType", "Title", "UpdatedAt" },
                values: new object[,]
                {
                    { 1, 1200m, 600m, "Fixed", 3, 1, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 29, 8, 33, 24, 204, DateTimeKind.Utc).AddTicks(7483), "USD", "Available", "Demo project: Build ASP.NET Core API. This synthetic listing is for P1 UI and backend testing.", "Mid", "demo-opportunity-1", true, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), 1, null, new DateTime(2026, 11, 20, 12, 0, 0, 0, DateTimeKind.Utc), "Demo", "Build ASP.NET Core API", new DateTime(2026, 11, 29, 8, 33, 24, 204, DateTimeKind.Utc).AddTicks(7483) },
                    { 2, 45m, 25m, "Hourly", 1, 2, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 29, 8, 33, 24, 205, DateTimeKind.Utc).AddTicks(6963), "USD", "Available", "Demo project: React Dashboard Redesign. This synthetic listing is for P1 UI and backend testing.", "Senior", "demo-opportunity-2", true, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), 2, null, new DateTime(2026, 11, 21, 12, 0, 0, 0, DateTimeKind.Utc), "Demo", "React Dashboard Redesign", new DateTime(2026, 11, 29, 8, 33, 24, 205, DateTimeKind.Utc).AddTicks(6963) },
                    { 3, 900m, 400m, "Fixed", 1, 3, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 29, 8, 33, 24, 205, DateTimeKind.Utc).AddTicks(6991), "USD", "Available", "Demo project: WordPress Business Website. This synthetic listing is for P1 UI and backend testing.", "Junior", "demo-opportunity-3", true, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), 3, null, new DateTime(2026, 11, 22, 12, 0, 0, 0, DateTimeKind.Utc), "Demo", "WordPress Business Website", new DateTime(2026, 11, 29, 8, 33, 24, 205, DateTimeKind.Utc).AddTicks(6991) },
                    { 4, 700m, 350m, "Fixed", 4, 4, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 29, 8, 33, 24, 205, DateTimeKind.Utc).AddTicks(6996), "USD", "Available", "Demo project: Python Data Analysis Report. This synthetic listing is for P1 UI and backend testing.", "Mid", "demo-opportunity-4", true, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), 4, null, new DateTime(2026, 11, 23, 12, 0, 0, 0, DateTimeKind.Utc), "Demo", "Python Data Analysis Report", new DateTime(2026, 11, 29, 8, 33, 24, 205, DateTimeKind.Utc).AddTicks(6996) },
                    { 5, 550m, 250m, "Fixed", 5, 5, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 29, 8, 33, 24, 205, DateTimeKind.Utc).AddTicks(6999), "USD", "Available", "Demo project: UI/UX Landing Page Concept. This synthetic listing is for P1 UI and backend testing.", "Mid", "demo-opportunity-5", true, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), 5, null, new DateTime(2026, 11, 24, 12, 0, 0, 0, DateTimeKind.Utc), "Demo", "UI/UX Landing Page Concept", new DateTime(2026, 11, 29, 8, 33, 24, 205, DateTimeKind.Utc).AddTicks(7000) },
                    { 6, 60m, 30m, "Hourly", 6, 2, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 11, 29, 8, 33, 24, 205, DateTimeKind.Utc).AddTicks(7002), "USD", "Available", "Demo project: Azure Deployment Automation. This synthetic listing is for P1 UI and backend testing.", "Senior", "demo-opportunity-6", true, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), 2, null, new DateTime(2026, 11, 25, 12, 0, 0, 0, DateTimeKind.Utc), "Demo", "Azure Deployment Automation", new DateTime(2026, 11, 29, 8, 33, 24, 205, DateTimeKind.Utc).AddTicks(7002) }
                });

            migrationBuilder.InsertData(
                table: "OpportunitySkills",
                columns: new[] { "OpportunityId", "SkillId", "IsRequired", "MinimumLevel" },
                values: new object[,]
                {
                    { 1, 3, true, "Advanced" },
                    { 1, 5, true, "Intermediate" },
                    { 2, 7, true, "Advanced" },
                    { 2, 8, true, "Advanced" },
                    { 3, 27, true, "Intermediate" },
                    { 4, 12, true, "Advanced" },
                    { 4, 35, true, "Intermediate" },
                    { 5, 25, true, "Advanced" },
                    { 5, 26, true, "Advanced" },
                    { 6, 28, true, "Advanced" },
                    { 6, 29, true, "Advanced" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Clients_PlatformId_ExternalClientId",
                table: "Clients",
                columns: new[] { "PlatformId", "ExternalClientId" },
                unique: true,
                filter: "[PlatformId] IS NOT NULL AND [ExternalClientId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_CategoryId",
                table: "Opportunities",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_ClientId",
                table: "Opportunities",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_IsActive",
                table: "Opportunities",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_PlatformId_ExternalOpportunityId",
                table: "Opportunities",
                columns: new[] { "PlatformId", "ExternalOpportunityId" },
                unique: true,
                filter: "[PlatformId] IS NOT NULL AND [ExternalOpportunityId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Opportunities_PublishedAt",
                table: "Opportunities",
                column: "PublishedAt");

            migrationBuilder.CreateIndex(
                name: "IX_OpportunitySkills_SkillId",
                table: "OpportunitySkills",
                column: "SkillId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OpportunitySkills");

            migrationBuilder.DropTable(
                name: "Opportunities");

            migrationBuilder.DropTable(
                name: "Clients");
        }
    }
}
