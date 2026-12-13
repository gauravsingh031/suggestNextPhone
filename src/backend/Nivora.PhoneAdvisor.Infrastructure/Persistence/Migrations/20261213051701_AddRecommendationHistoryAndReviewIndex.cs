using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nivora.PhoneAdvisor.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRecommendationHistoryAndReviewIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reviews_SmartphoneId",
                table: "Reviews");

            migrationBuilder.DropIndex(
                name: "IX_Reviews_Source_ExternalReviewId",
                table: "Reviews");

            migrationBuilder.CreateTable(
                name: "RecommendationHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SearchCriteria = table.Column<string>(type: "jsonb", nullable: false),
                    RecommendedSmartphones = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecommendationHistories", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_SmartphoneId_Source_ExternalReviewId",
                table: "Reviews",
                columns: new[] { "SmartphoneId", "Source", "ExternalReviewId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecommendationHistories_CreatedAt",
                table: "RecommendationHistories",
                column: "CreatedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecommendationHistories");

            migrationBuilder.DropIndex(
                name: "IX_Reviews_SmartphoneId_Source_ExternalReviewId",
                table: "Reviews");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_SmartphoneId",
                table: "Reviews",
                column: "SmartphoneId");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_Source_ExternalReviewId",
                table: "Reviews",
                columns: new[] { "Source", "ExternalReviewId" },
                unique: true);
        }
    }
}
