using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TogoleseSolidarity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContributionPurposes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PurposeName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContributionPurposes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Members",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    FirstName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Telephone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Address = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Postcode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    City = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsEligibleToClaim = table.Column<bool>(type: "bit", nullable: false),
                    IsAdmin = table.Column<bool>(type: "bit", nullable: false),
                    NextOfKin = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NextOfKinContact = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Relationship = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    TotalClaimRemain = table.Column<int>(type: "int", nullable: false),
                    MembershipDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Members", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Claims",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ClaimType = table.Column<int>(type: "int", nullable: false),
                    NextOfKinName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NextOfKinContact = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    ClaimDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Claims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Claims_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MembershipContributions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ContributionPurposeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Amount = table.Column<long>(type: "bigint", nullable: false),
                    Currency = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DateOfContribution = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MemberId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PaymentStatus = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MembershipContributions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MembershipContributions_ContributionPurposes_ContributionPurposeId",
                        column: x => x.ContributionPurposeId,
                        principalTable: "ContributionPurposes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MembershipContributions_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "ContributionPurposes",
                columns: new[] { "Id", "Description", "EndDate", "PurposeName", "StartDate", "Status" },
                values: new object[,]
                {
                    { new Guid("0b1373d6-a9b2-4fe0-b3b1-d2f7216da1de"), "for Smith ilness desc", null, "Smith ilness", new DateTime(2025, 9, 13, 0, 0, 0, 0, DateTimeKind.Unspecified), 0 },
                    { new Guid("2daa3132-bc7b-44af-9793-31d85e9af319"), "for John Illness test desc", null, "John Illness", new DateTime(2025, 10, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 0 }
                });

            migrationBuilder.InsertData(
                table: "Members",
                columns: new[] { "Id", "Address", "City", "DateOfBirth", "Email", "FirstName", "IsActive", "IsAdmin", "IsEligibleToClaim", "LastName", "MembershipDate", "NextOfKin", "NextOfKinContact", "Postcode", "Relationship", "Telephone", "Title", "TotalClaimRemain" },
                values: new object[,]
                {
                    { new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"), "34 Bentley road", "Birmingham", new DateTime(1980, 11, 20, 0, 0, 0, 0, DateTimeKind.Unspecified), "john@mail.com", "Brenda", true, false, true, "Love", new DateTime(2025, 10, 2, 0, 0, 0, 0, DateTimeKind.Local), "John", "07459999999", "BR3 1AS", "brother", "07126678342", "Miss", 2 },
                    { new Guid("d050288a-90f0-4066-a266-aff20730d1c9"), "5 Batman garden", "Nottingham", new DateTime(1970, 7, 30, 0, 0, 0, 0, DateTimeKind.Unspecified), "jenny@mail.com", "Smith", true, false, true, "Joe", new DateTime(2025, 10, 2, 0, 0, 0, 0, DateTimeKind.Local), "Jenny", "07459999999", "NG5 9AQ", "wife", "07894432123", "Mr", 2 },
                    { new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"), "34 Bentley road", "Birmingham", new DateTime(2000, 1, 31, 0, 0, 0, 0, DateTimeKind.Unspecified), "brandan@mail.com", "John", true, true, true, "Doe", new DateTime(2025, 10, 2, 0, 0, 0, 0, DateTimeKind.Local), "Brenda", "07459999999", "BR3 1AS", "sister", "07458893212", "Mr", 2 }
                });

            migrationBuilder.InsertData(
                table: "MembershipContributions",
                columns: new[] { "Id", "Amount", "ContributionPurposeId", "Currency", "DateOfContribution", "MemberId", "PaymentStatus" },
                values: new object[,]
                {
                    { new Guid("0d32dd18-4be0-4a8d-9187-741f6e98ade7"), 0L, new Guid("2daa3132-bc7b-44af-9793-31d85e9af319"), null, new DateTime(2023, 1, 15, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("f854fea5-35bd-4db4-9dc7-175b92e0cdc8"), 2 },
                    { new Guid("c38aae83-415a-4817-a364-a0af9491a5dd"), 10L, new Guid("0b1373d6-a9b2-4fe0-b3b1-d2f7216da1de"), null, new DateTime(2025, 6, 25, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("d050288a-90f0-4066-a266-aff20730d1c9"), 2 },
                    { new Guid("d61ff624-9498-4d9c-a008-8863e1fe540b"), 5L, new Guid("0b1373d6-a9b2-4fe0-b3b1-d2f7216da1de"), null, new DateTime(2024, 12, 12, 0, 0, 0, 0, DateTimeKind.Unspecified), new Guid("6451870a-f428-48b4-a839-1635b8cfd98a"), 2 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Claims_MemberId",
                table: "Claims",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_MembershipContributions_ContributionPurposeId",
                table: "MembershipContributions",
                column: "ContributionPurposeId");

            migrationBuilder.CreateIndex(
                name: "IX_MembershipContributions_MemberId",
                table: "MembershipContributions",
                column: "MemberId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Claims");

            migrationBuilder.DropTable(
                name: "MembershipContributions");

            migrationBuilder.DropTable(
                name: "ContributionPurposes");

            migrationBuilder.DropTable(
                name: "Members");
        }
    }
}
