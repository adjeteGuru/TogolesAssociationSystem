using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TogoleseSolidarity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class addPasswordMechanism : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FailedLoginAttempts",
                table: "Members",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LockoutEnd",
                table: "Members",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                table: "Members",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"),
                columns: new[] { "FailedLoginAttempts", "LockoutEnd", "MembershipDate", "PasswordHash" },
                values: new object[] { 0, null, new DateTime(2025, 12, 7, 0, 0, 0, 0, DateTimeKind.Local), null });

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("d050288a-90f0-4066-a266-aff20730d1c9"),
                columns: new[] { "FailedLoginAttempts", "LockoutEnd", "MembershipDate", "PasswordHash" },
                values: new object[] { 0, null, new DateTime(2025, 12, 7, 0, 0, 0, 0, DateTimeKind.Local), null });

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"),
                columns: new[] { "FailedLoginAttempts", "LockoutEnd", "MembershipDate", "PasswordHash" },
                values: new object[] { 0, null, new DateTime(2025, 12, 7, 0, 0, 0, 0, DateTimeKind.Local), null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FailedLoginAttempts",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "LockoutEnd",
                table: "Members");

            migrationBuilder.DropColumn(
                name: "PasswordHash",
                table: "Members");

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"),
                column: "MembershipDate",
                value: new DateTime(2025, 12, 6, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("d050288a-90f0-4066-a266-aff20730d1c9"),
                column: "MembershipDate",
                value: new DateTime(2025, 12, 6, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"),
                column: "MembershipDate",
                value: new DateTime(2025, 12, 6, 0, 0, 0, 0, DateTimeKind.Local));
        }
    }
}
