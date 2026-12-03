using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FreelanceRadar.Migrations
{
    public partial class UpdatePortfolioProjectContract : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Title",
                table: "Portfolios",
                newName: "ProjectName");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Portfolios",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAt",
                table: "Portfolios",
                type: "datetime2",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE [Portfolios] SET [CreatedAt] = SYSUTCDATETIME(), [UpdatedAt] = SYSUTCDATETIME();");

            migrationBuilder.AlterColumn<DateTime>(
                name: "CreatedAt",
                table: "Portfolios",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "UpdatedAt",
                table: "Portfolios",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "datetime2",
                oldNullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Portfolios");

            migrationBuilder.DropColumn(
                name: "UpdatedAt",
                table: "Portfolios");

            migrationBuilder.RenameColumn(
                name: "ProjectName",
                table: "Portfolios",
                newName: "Title");
        }
    }
}
