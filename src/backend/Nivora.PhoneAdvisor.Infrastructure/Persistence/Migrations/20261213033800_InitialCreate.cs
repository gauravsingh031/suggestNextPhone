using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Nivora.PhoneAdvisor.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Brands",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Brands", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Smartphones",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BrandId = table.Column<Guid>(type: "uuid", nullable: false),
                    Model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ModelNumber = table.Column<string>(type: "text", nullable: true),
                    ReleaseDate = table.Column<DateOnly>(type: "date", nullable: true),
                    OperatingSystem = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Processor = table.Column<string>(type: "text", nullable: true),
                    BatteryCapacityMah = table.Column<int>(type: "integer", nullable: true),
                    ChargingWattage = table.Column<int>(type: "integer", nullable: true),
                    DisplaySizeInches = table.Column<decimal>(type: "numeric(3,1)", precision: 3, scale: 1, nullable: true),
                    DisplayTechnology = table.Column<string>(type: "text", nullable: true),
                    RefreshRateHz = table.Column<int>(type: "integer", nullable: true),
                    RearCameraSpecifications = table.Column<string>(type: "text", nullable: true),
                    FrontCameraSpecifications = table.Column<string>(type: "text", nullable: true),
                    SoftwareUpdatePolicy = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Smartphones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Smartphones_Brands_BrandId",
                        column: x => x.BrandId,
                        principalTable: "Brands",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SmartphoneVariants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SmartphoneId = table.Column<Guid>(type: "uuid", nullable: false),
                    RAMGb = table.Column<int>(type: "integer", nullable: false),
                    StorageGb = table.Column<int>(type: "integer", nullable: false),
                    Color = table.Column<string>(type: "text", nullable: true),
                    Region = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    SKU = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmartphoneVariants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmartphoneVariants_Smartphones_SmartphoneId",
                        column: x => x.SmartphoneId,
                        principalTable: "Smartphones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SmartphonePrices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SmartphoneVariantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Retailer = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ProductUrl = table.Column<string>(type: "text", nullable: true),
                    LastVerifiedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmartphonePrices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SmartphonePrices_SmartphoneVariants_SmartphoneVariantId",
                        column: x => x.SmartphoneVariantId,
                        principalTable: "SmartphoneVariants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Brands",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { new Guid("11111111-1111-1111-1111-111111111111"), "Samsung" },
                    { new Guid("22222222-2222-2222-2222-222222222222"), "Xiaomi" },
                    { new Guid("33333333-3333-3333-3333-333333333333"), "Google" },
                    { new Guid("44444444-4444-4444-4444-444444444444"), "OnePlus" }
                });

            migrationBuilder.InsertData(
                table: "Smartphones",
                columns: new[] { "Id", "BatteryCapacityMah", "BrandId", "ChargingWattage", "CreatedAt", "DisplaySizeInches", "DisplayTechnology", "FrontCameraSpecifications", "Model", "ModelNumber", "OperatingSystem", "Processor", "RearCameraSpecifications", "RefreshRateHz", "ReleaseDate", "SoftwareUpdatePolicy", "UpdatedAt" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), 5000, new Guid("11111111-1111-1111-1111-111111111111"), 25, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 6.6m, null, null, "Galaxy A35 5G", null, "Android", "Exynos 1380", null, 120, new DateOnly(2024, 3, 11), null, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { new Guid("10000000-0000-0000-0000-000000000002"), 5000, new Guid("22222222-2222-2222-2222-222222222222"), 120, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 6.67m, null, null, "Redmi Note 13 Pro+", null, "Android", "MediaTek Dimensity 7200 Ultra", null, 120, new DateOnly(2024, 1, 4), null, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { new Guid("10000000-0000-0000-0000-000000000003"), 4492, new Guid("33333333-3333-3333-3333-333333333333"), 18, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 6.1m, null, null, "Pixel 8a", null, "Android", "Google Tensor G3", null, 120, new DateOnly(2024, 5, 7), null, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) },
                    { new Guid("10000000-0000-0000-0000-000000000004"), 5000, new Guid("44444444-4444-4444-4444-444444444444"), 80, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 6.7m, null, null, "Nord CE 3", null, "Android", "Qual Qualcomm Snapdragon 782G", null, 120, new DateOnly(2023, 7, 1), null, new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)) }
                });

            migrationBuilder.InsertData(
                table: "SmartphoneVariants",
                columns: new[] { "Id", "Color", "RAMGb", "Region", "SKU", "SmartphoneId", "StorageGb" },
                values: new object[,]
                {
                    { new Guid("20000000-0000-0000-0000-000000000001"), null, 8, "IN", "DEV-GALAXY-A35-5G-8-128", new Guid("10000000-0000-0000-0000-000000000001"), 128 },
                    { new Guid("20000000-0000-0000-0000-000000000002"), null, 8, "IN", "DEV-REDMI-NOTE-13-PRO+-8-128", new Guid("10000000-0000-0000-0000-000000000002"), 128 },
                    { new Guid("20000000-0000-0000-0000-000000000003"), null, 8, "IN", "DEV-PIXEL-8A-8-128", new Guid("10000000-0000-0000-0000-000000000003"), 128 },
                    { new Guid("20000000-0000-0000-0000-000000000004"), null, 8, "IN", "DEV-NORD-CE-3-8-128", new Guid("10000000-0000-0000-0000-000000000004"), 128 }
                });

            migrationBuilder.InsertData(
                table: "SmartphonePrices",
                columns: new[] { "Id", "Currency", "LastVerifiedAt", "Price", "ProductUrl", "Retailer", "SmartphoneVariantId" },
                values: new object[,]
                {
                    { new Guid("30000000-0000-0000-0000-000000000001"), "INR", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 27999m, null, "Development seed data", new Guid("20000000-0000-0000-0000-000000000001") },
                    { new Guid("30000000-0000-0000-0000-000000000002"), "INR", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 31999m, null, "Development seed data", new Guid("20000000-0000-0000-0000-000000000002") },
                    { new Guid("30000000-0000-0000-0000-000000000003"), "INR", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 49999m, null, "Development seed data", new Guid("20000000-0000-0000-0000-000000000003") },
                    { new Guid("30000000-0000-0000-0000-000000000004"), "INR", new DateTimeOffset(new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), 24999m, null, "Development seed data", new Guid("20000000-0000-0000-0000-000000000004") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Brands_Name",
                table: "Brands",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SmartphonePrices_LastVerifiedAt",
                table: "SmartphonePrices",
                column: "LastVerifiedAt");

            migrationBuilder.CreateIndex(
                name: "IX_SmartphonePrices_SmartphoneVariantId",
                table: "SmartphonePrices",
                column: "SmartphoneVariantId");

            migrationBuilder.CreateIndex(
                name: "IX_Smartphones_BrandId",
                table: "Smartphones",
                column: "BrandId");

            migrationBuilder.CreateIndex(
                name: "IX_Smartphones_Model",
                table: "Smartphones",
                column: "Model");

            migrationBuilder.CreateIndex(
                name: "IX_Smartphones_ReleaseDate",
                table: "Smartphones",
                column: "ReleaseDate");

            migrationBuilder.CreateIndex(
                name: "IX_SmartphoneVariants_RAMGb_StorageGb",
                table: "SmartphoneVariants",
                columns: new[] { "RAMGb", "StorageGb" });

            migrationBuilder.CreateIndex(
                name: "IX_SmartphoneVariants_SmartphoneId",
                table: "SmartphoneVariants",
                column: "SmartphoneId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SmartphonePrices");

            migrationBuilder.DropTable(
                name: "SmartphoneVariants");

            migrationBuilder.DropTable(
                name: "Smartphones");

            migrationBuilder.DropTable(
                name: "Brands");
        }
    }
}
