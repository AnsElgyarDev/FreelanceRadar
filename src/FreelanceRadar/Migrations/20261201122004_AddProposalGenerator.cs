using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FreelanceRadar.Migrations
{
    /// <inheritdoc />
    public partial class AddProposalGenerator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProposalGenerations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<int>(type: "int", nullable: true),
                    AdditionalInstructions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    QuestionsJson = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: true),
                    AnswersJson = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: true),
                    AnswersApproved = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProposalGenerations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProposalGenerations_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ProposalGenerations_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Proposals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OpportunityId = table.Column<int>(type: "int", nullable: true),
                    GenerationId = table.Column<int>(type: "int", nullable: false),
                    Style = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", maxLength: 10000, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    IsEdited = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Proposals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Proposals_Opportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "Opportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_Proposals_ProposalGenerations_GenerationId",
                        column: x => x.GenerationId,
                        principalTable: "ProposalGenerations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Proposals_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.NoAction);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProposalGenerations_OpportunityId",
                table: "ProposalGenerations",
                column: "OpportunityId");

            migrationBuilder.CreateIndex(
                name: "IX_ProposalGenerations_UserId_OpportunityId_CreatedAt",
                table: "ProposalGenerations",
                columns: new[] { "UserId", "OpportunityId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_GenerationId",
                table: "Proposals",
                column: "GenerationId");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_OpportunityId_Style_Version",
                table: "Proposals",
                columns: new[] { "OpportunityId", "Style", "Version" },
                unique: true,
                filter: "[OpportunityId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Proposals_UserId_OpportunityId_Style_Version",
                table: "Proposals",
                columns: new[] { "UserId", "OpportunityId", "Style", "Version" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Proposals");

            migrationBuilder.DropTable(
                name: "ProposalGenerations");
        }
    }
}
