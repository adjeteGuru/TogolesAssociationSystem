using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TogoleseSolidarity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddUnpaidLog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "MembershipContributions",
                keyColumn: "Id",
                keyValue: new Guid("0d32dd18-4be0-4a8d-9187-741f6e98ade7"));

            migrationBuilder.DeleteData(
                table: "MembershipContributions",
                keyColumn: "Id",
                keyValue: new Guid("c38aae83-415a-4817-a364-a0af9491a5dd"));

            migrationBuilder.DeleteData(
                table: "MembershipContributions",
                keyColumn: "Id",
                keyValue: new Guid("d61ff624-9498-4d9c-a008-8863e1fe540b"));

            migrationBuilder.DeleteData(
                table: "ContributionPurposes",
                keyColumn: "Id",
                keyValue: new Guid("0b1373d6-a9b2-4fe0-b3b1-d2f7216da1de"));

            migrationBuilder.DeleteData(
                table: "ContributionPurposes",
                keyColumn: "Id",
                keyValue: new Guid("2daa3132-bc7b-44af-9793-31d85e9af319"));

            migrationBuilder.CreateTable(
                name: "UnpaidContributionLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContributionPurposeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoggedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Note = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnpaidContributionLogs", x => x.Id);
                });

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"),
                column: "MembershipDate",
                value: new DateTime(2025, 10, 3, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("d050288a-90f0-4066-a266-aff20730d1c9"),
                column: "MembershipDate",
                value: new DateTime(2025, 10, 3, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"),
                column: "MembershipDate",
                value: new DateTime(2025, 10, 3, 0, 0, 0, 0, DateTimeKind.Local));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UnpaidContributionLogs");

            migrationBuilder.InsertData(
                table: "ContributionPurposes",
                columns: new[] { "Id", "Description", "EndDate", "PurposeName", "StartDate", "Status" },
                values: new object[,]
                {
                    { new Guid("0b1373d6-a9b2-4fe0-b3b1-d2f7216da1de"), "for Smith ilness desc", null, "Smith ilness", new DateTime(2025, 9, 13, 0, 0, 0, 0, DateTimeKind.Unspecified), 0 },
                    { new Guid("2daa3132-bc7b-44af-9793-31d85e9af319"), "for John Illness test desc", null, "John Illness", new DateTime(2025, 10, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 0 }
                });

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"),
                column: "MembershipDate",
                value: new DateTime(2025, 10, 2, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("d050288a-90f0-4066-a266-aff20730d1c9"),
                column: "MembershipDate",
                value: new DateTime(2025, 10, 2, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.UpdateData(
                table: "Members",
                keyColumn: "Id",
                keyValue: new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"),
                column: "MembershipDate",
                value: new DateTime(2025, 10, 2, 0, 0, 0, 0, DateTimeKind.Local));

            migrationBuilder.InsertData(
                table: "MembershipContributions",
                columns: new[] { "Id", "Amount", "ContributionPurposeId", "Currency", "DateOfContribution", "MemberId", "PaymentStatus" },
                values: new object[,]
                {
                    { new Guid("0d32dd18-4be0-4a8d-9187-741f6e98ade7"), 0L, new Guid("2daa3132-bc7b-44af-9793-31d85e9af319"), null, new DateTime(2023, 1, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"), 2 },
                    { new Guid("c38aae83-415a-4817-a364-a0af9491a5dd"), 10L, new Guid("0b1373d6-a9b2-4fe0-b3b1-d2f7216da1de"), null, new DateTime(2025, 6, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("d050288a-90f0-4066-a266-aff20730d1c9"), 2 },
                    { new Guid("d61ff624-9498-4d9c-a008-8863e1fe540b"), 5L, new Guid("0b1373d6-a9b2-4fe0-b3b1-d2f7216da1de"), null, new DateTime(2024, 12, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"), 2 }
                });
        }
    }
}
