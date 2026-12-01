using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstitutionalDiwan.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261130083551_Drop_Employee_Legacy_JobTitle : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Phase 6 guard: every legacy free-text title must already point at the catalog, otherwise
        // dropping the column would lose data. Rows that never had a title stay as they are.
        migrationBuilder.Sql("""
            IF EXISTS (
                SELECT 1 FROM [EMPLOYEES]
                WHERE [JobTitleAr] IS NOT NULL
                  AND LTRIM(RTRIM([JobTitleAr])) <> ''
                  AND [JobTitleId] IS NULL)
                THROW 50000, 'EMPLOYEES.JobTitleAr still holds values without JobTitleId; run the phase-2 promotion first.', 1;
            """);

        migrationBuilder.DropColumn(
            name: "JobTitleAr",
            table: "EMPLOYEES");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "JobTitleAr",
            table: "EMPLOYEES",
            type: "nvarchar(150)",
            maxLength: 150,
            nullable: true);
    }
}
