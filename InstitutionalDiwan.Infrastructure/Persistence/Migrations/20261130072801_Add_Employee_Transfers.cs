using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstitutionalDiwan.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261130072801_Add_Employee_Transfers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "EMPLOYEE_TRANSFERS",
            columns: table => new
            {
                EmployeeTransferId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                FromDepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ToDepartmentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EffectiveDate = table.Column<DateTime>(type: "datetime2(3)", nullable: false),
                Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                RecordedByUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2(3)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EMPLOYEE_TRANSFERS", x => x.EmployeeTransferId);
                table.ForeignKey(
                    name: "FK_EMPLOYEE_TRANSFERS_EMPLOYEES_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "EMPLOYEES",
                    principalColumn: "EmployeeId",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EMPLOYEE_TRANSFERS_EMPLOYEE_DATE",
            table: "EMPLOYEE_TRANSFERS",
            columns: new[] { "EmployeeId", "EffectiveDate" });

        // One appointment line per existing employee, dated at the hire date recorded by the HR phase.
        migrationBuilder.Sql("""
            INSERT INTO [EMPLOYEE_TRANSFERS]
                ([EmployeeTransferId], [EmployeeId], [FromDepartmentId], [ToDepartmentId],
                 [EffectiveDate], [Reason], [RecordedByUserId], [CreatedAt])
            SELECT NEWID(), e.[EmployeeId], NULL, e.[DepartmentId], e.[HireDate], NULL, NULL, SYSUTCDATETIME()
            FROM [EMPLOYEES] AS e
            WHERE NOT EXISTS (
                SELECT 1 FROM [EMPLOYEE_TRANSFERS] AS t WHERE t.[EmployeeId] = e.[EmployeeId]);
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EMPLOYEE_TRANSFERS");
    }
}
