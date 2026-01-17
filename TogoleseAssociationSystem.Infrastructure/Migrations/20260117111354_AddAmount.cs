using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TogoleseSolidarity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAmount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Amount",
                table: "Campaigns",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"),
                column: "MembershipDate",
                value: new DateTime(2026, 1, 17, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("d050288a-90f0-4066-a266-aff20730d1c9"),
                column: "MembershipDate",
                value: new DateTime(2026, 1, 17, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"),
                column: "MembershipDate",
                value: new DateTime(2026, 1, 17, 0, 0, 0, 0, DateTimeKind.Local));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Amount",
                table: "Campaigns");

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"),
                column: "MembershipDate",
                value: new DateTime(2025, 12, 7, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("d050288a-90f0-4066-a266-aff20730d1c9"),
                column: "MembershipDate",
                value: new DateTime(2025, 12, 7, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"),
                column: "MembershipDate",
                value: new DateTime(2025, 12, 7, 0, 0, 0, 0, DateTimeKind.Local));
        }
    }
}
