using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TogoleseSolidarity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EventCampaigns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EventDate",
                table: "Campaigns",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CommunityFeatures",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EventCampaignsEnabled = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityFeatures", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "CommunityFeatures",
                columns: new[] { "Id", "EventCampaignsEnabled" },
                values: new object[] { 1, false });

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM Campaigns WHERE ClaimType = 2) THROW 51000, 'Event campaign history must be preserved before rolling back this migration.', 1;");
            migrationBuilder.DropTable(
                name: "CommunityFeatures");

            migrationBuilder.DropColumn(
                name: "EventDate",
                table: "Campaigns");

        }
    }
}
