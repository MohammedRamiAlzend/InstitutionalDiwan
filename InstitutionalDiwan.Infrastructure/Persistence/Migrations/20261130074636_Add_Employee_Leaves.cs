using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstitutionalDiwan.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261130074636_Add_Employee_Leaves : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "DefaultAnnualPaidLeaveDays",
            table: "INSTITUTION_SETTINGS",
            type: "int",
            nullable: false,
            defaultValue: 15);

        migrationBuilder.AddColumn<int>(
            name: "PaidLeaveOverride",
            table: "EMPLOYEES",
            type: "int",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "EMPLOYEE_LEAVE_TYPES",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false),
                IsPaid = table.Column<bool>(type: "bit", nullable: false),
                Desc = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                DescAr = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                IsDefault = table.Column<bool>(type: "bit", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EMPLOYEE_LEAVE_TYPES", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "EMPLOYEE_LEAVES",
            columns: table => new
            {
                EmployeeLeaveId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                LeaveTypeId = table.Column<int>(type: "int", nullable: false),
                StartDate = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                EndDate = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                Days = table.Column<int>(type: "int", nullable: false),
                Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EMPLOYEE_LEAVES", x => x.EmployeeLeaveId);
                table.ForeignKey(
                    name: "FK_EMPLOYEE_LEAVES_EMPLOYEES_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "EMPLOYEES",
                    principalColumn: "EmployeeId",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_EMPLOYEE_LEAVES_EMPLOYEE_LEAVE_TYPES_LeaveTypeId",
                    column: x => x.LeaveTypeId,
                    principalTable: "EMPLOYEE_LEAVE_TYPES",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EMPLOYEE_LEAVES_EMPLOYEE_START",
            table: "EMPLOYEE_LEAVES",
            columns: new[] { "EmployeeId", "StartDate" });

        migrationBuilder.CreateIndex(
            name: "IX_EMPLOYEE_LEAVES_LeaveTypeId",
            table: "EMPLOYEE_LEAVES",
            column: "LeaveTypeId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EMPLOYEE_LEAVES");

        migrationBuilder.DropTable(
            name: "EMPLOYEE_LEAVE_TYPES");

        migrationBuilder.DropColumn(
            name: "DefaultAnnualPaidLeaveDays",
            table: "INSTITUTION_SETTINGS");

        migrationBuilder.DropColumn(
            name: "PaidLeaveOverride",
            table: "EMPLOYEES");
    }
}
