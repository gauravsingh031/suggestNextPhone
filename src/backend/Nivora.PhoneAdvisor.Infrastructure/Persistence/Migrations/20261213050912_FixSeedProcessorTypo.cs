using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nivora.PhoneAdvisor.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FixSeedProcessorTypo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Smartphones",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000004"),
                column: "Processor",
                value: "Qualcomm Snapdragon 782G");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Smartphones",
                keyColumn: "Id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000004"),
                column: "Processor",
                value: "Qual Qualcomm Snapdragon 782G");
        }
    }
}
