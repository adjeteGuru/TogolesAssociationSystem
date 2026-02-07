using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TogoleseSolidarity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDoB : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DateOfBirth",
                table: "Members");

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"),
                column: "MembershipDate",
                value: new DateTime(2026, 2, 7, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("d050288a-90f0-4066-a266-aff20730d1c9"),
                column: "MembershipDate",
                value: new DateTime(2026, 2, 7, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"),
                column: "MembershipDate",
                value: new DateTime(2026, 2, 7, 0, 0, 0, 0, DateTimeKind.Local));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DateOfBirth",
                table: "Members",
                type: "datetime2",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"),
                columns: new[] { "DateOfBirth", "MembershipDate" },
                values: new object[] { new DateTime(1980, 11, 20, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 1, 17, 0, 0, 0, 0, DateTimeKind.Local) });

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("d050288a-90f0-4066-a266-aff20730d1c9"),
                columns: new[] { "DateOfBirth", "MembershipDate" },
                values: new object[] { new DateTime(1970, 7, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 1, 17, 0, 0, 0, 0, DateTimeKind.Local) });

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"),
                columns: new[] { "DateOfBirth", "MembershipDate" },
                values: new object[] { new DateTime(2000, 1, 31, 0, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 1, 17, 0, 0, 0, 0, DateTimeKind.Local) });
        }
    }
}
