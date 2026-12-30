using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TogoleseSolidarity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PreserveDeceasedContributionHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contributions_Members_MemberId",
                table: "Contributions");

            migrationBuilder.AlterColumn<Guid>(
                name: "MemberId",
                table: "Contributions",
                type: "uniqueidentifier",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier");

            migrationBuilder.AddColumn<Guid>(
                name: "ArchivedContributorId",
                table: "Contributions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArchivedFirstName",
                table: "Contributions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ArchivedLastName",
                table: "Contributions",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BeneficiaryName",
                table: "Campaigns",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Contributions_Members_MemberId",
                table: "Contributions",
                column: "MemberId",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM Contributions WHERE MemberId IS NULL) OR EXISTS (SELECT 1 FROM Campaigns WHERE BeneficiaryName IS NOT NULL) THROW 51000, 'Archived campaign and contribution history must be preserved before rolling back this migration.', 1;");

            migrationBuilder.DropForeignKey(
                name: "FK_Contributions_Members_MemberId",
                table: "Contributions");

            migrationBuilder.DropColumn(
                name: "ArchivedContributorId",
                table: "Contributions");

            migrationBuilder.DropColumn(
                name: "ArchivedFirstName",
                table: "Contributions");

            migrationBuilder.DropColumn(
                name: "ArchivedLastName",
                table: "Contributions");

            migrationBuilder.DropColumn(
                name: "BeneficiaryName",
                table: "Campaigns");

            migrationBuilder.AlterColumn<Guid>(
                name: "MemberId",
                table: "Contributions",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Contributions_Members_MemberId",
                table: "Contributions",
                column: "MemberId",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
