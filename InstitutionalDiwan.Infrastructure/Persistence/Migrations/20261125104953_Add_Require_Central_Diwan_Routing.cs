using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InstitutionalDiwan.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261125104953_Add_Require_Central_Diwan_Routing : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "RequireCentralDiwanRouting",
            table: "INSTITUTION_SETTINGS",
            type: "bit",
            nullable: false,
            defaultValue: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "RequireCentralDiwanRouting",
            table: "INSTITUTION_SETTINGS");
    }
}
