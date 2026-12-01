using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstitutionalDiwan.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261130070810_Add_Employee_Hr_Fields : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "ContractTypeId",
            table: "EMPLOYEES",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "HireDate",
            table: "EMPLOYEES",
            type: "datetime2(3)",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

        migrationBuilder.AddColumn<int>(
            name: "JobTitleId",
            table: "EMPLOYEES",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "NationalId",
            table: "EMPLOYEES",
            type: "nvarchar(30)",
            maxLength: 30,
            nullable: true);

        // Every existing row predates the HR fields: its creation date is the best available hire date.
        migrationBuilder.Sql("UPDATE [EMPLOYEES] SET [HireDate] = CAST([CreatedAt] AS datetime2(3));");

        // Promote each distinct legacy free-text job title into the catalog, then link the rows.
        migrationBuilder.Sql("""
            DECLARE @nextId int = ISNULL((SELECT MAX([Id]) FROM [EMPLOYEE_JOB_TITLES]), 0);

            ;WITH DistinctTitles AS (
                SELECT DISTINCT LTRIM(RTRIM([JobTitleAr])) AS TitleAr
                FROM [EMPLOYEES]
                WHERE [JobTitleAr] IS NOT NULL AND LTRIM(RTRIM([JobTitleAr])) <> ''
            ),
            NewTitles AS (
                SELECT TitleAr, ROW_NUMBER() OVER (ORDER BY TitleAr) AS RowNo
                FROM DistinctTitles
                WHERE NOT EXISTS (
                    SELECT 1 FROM [EMPLOYEE_JOB_TITLES] AS jt WHERE jt.[DescAr] = DistinctTitles.TitleAr)
            )
            INSERT INTO [EMPLOYEE_JOB_TITLES] ([Id], [Desc], [DescAr], [IsActive], [IsDefault], [CreatedAt])
            SELECT @nextId + RowNo, TitleAr, TitleAr, 1, 0, SYSUTCDATETIME()
            FROM NewTitles;

            UPDATE e
            SET [JobTitleId] = jt.[Id]
            FROM [EMPLOYEES] AS e
            JOIN [EMPLOYEE_JOB_TITLES] AS jt ON jt.[DescAr] = e.[JobTitleAr]
            WHERE e.[JobTitleId] IS NULL;
            """);

        migrationBuilder.CreateIndex(
            name: "IX_EMPLOYEES_CONTRACT_TYPE",
            table: "EMPLOYEES",
            column: "ContractTypeId");

        migrationBuilder.CreateIndex(
            name: "IX_EMPLOYEES_JOB_TITLE",
            table: "EMPLOYEES",
            column: "JobTitleId");

        migrationBuilder.CreateIndex(
            name: "UX_EMPLOYEES_NATIONAL_ID",
            table: "EMPLOYEES",
            column: "NationalId",
            unique: true,
            filter: "[NationalId] IS NOT NULL");

        migrationBuilder.AddForeignKey(
            name: "FK_EMPLOYEES_EMPLOYEE_CONTRACT_TYPES_ContractTypeId",
            table: "EMPLOYEES",
            column: "ContractTypeId",
            principalTable: "EMPLOYEE_CONTRACT_TYPES",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_EMPLOYEES_EMPLOYEE_JOB_TITLES_JobTitleId",
            table: "EMPLOYEES",
            column: "JobTitleId",
            principalTable: "EMPLOYEE_JOB_TITLES",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_EMPLOYEES_EMPLOYEE_CONTRACT_TYPES_ContractTypeId",
            table: "EMPLOYEES");

        migrationBuilder.DropForeignKey(
            name: "FK_EMPLOYEES_EMPLOYEE_JOB_TITLES_JobTitleId",
            table: "EMPLOYEES");

        migrationBuilder.DropIndex(
            name: "IX_EMPLOYEES_CONTRACT_TYPE",
            table: "EMPLOYEES");

        migrationBuilder.DropIndex(
            name: "IX_EMPLOYEES_JOB_TITLE",
            table: "EMPLOYEES");

        migrationBuilder.DropIndex(
            name: "UX_EMPLOYEES_NATIONAL_ID",
            table: "EMPLOYEES");

        migrationBuilder.DropColumn(
            name: "ContractTypeId",
            table: "EMPLOYEES");

        migrationBuilder.DropColumn(
            name: "HireDate",
            table: "EMPLOYEES");

        migrationBuilder.DropColumn(
            name: "JobTitleId",
            table: "EMPLOYEES");

        migrationBuilder.DropColumn(
            name: "NationalId",
            table: "EMPLOYEES");
    }
}
