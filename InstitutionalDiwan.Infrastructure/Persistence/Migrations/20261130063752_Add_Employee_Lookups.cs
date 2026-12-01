using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstitutionalDiwan.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261130063752_Add_Employee_Lookups : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EMPLOYEE_CONTRACT_TYPES",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                Desc = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                DescAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                IsDefault = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EMPLOYEE_CONTRACT_TYPES", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "EMPLOYEE_JOB_TITLES",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                Desc = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                DescAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                IsDefault = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EMPLOYEE_JOB_TITLES", x => x.Id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EMPLOYEE_CONTRACT_TYPES");

        migrationBuilder.DropTable(
            name: "EMPLOYEE_JOB_TITLES");
    }
}
