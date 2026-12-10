using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TogoleseSolidarity.Infrastructure.Database;

#nullable disable

namespace TogoleseSolidarity.Infrastructure.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261204130000_AdminTemporaryPasswordReset")]
public sealed class AdminTemporaryPasswordReset : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "MustChangePassword",
            table: "Members",
            type: "bit",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTime>(
            name: "TemporaryPasswordExpiresAt",
            table: "Members",
            type: "datetime2",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "MustChangePassword",
            table: "Members");

        migrationBuilder.DropColumn(
            name: "TemporaryPasswordExpiresAt",
            table: "Members");
    }
}
