using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDemoSeedProvenanceAndStoreSetup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "Warehouses",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "Warehouses",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "Warehouses",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "ShippingMethods",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "ShippingMethods",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "ShippingMethods",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "PromotionCampaigns",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "PromotionCampaigns",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "PromotionCampaigns",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "ProductVariants",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "ProductVariants",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "ProductVariants",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "Products",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "Products",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "ProductImages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "ProductImages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "ProductImages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "HomeSections",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "HomeSections",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "HomeSections",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "Coupons",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "Coupons",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "Coupons",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "CmsPages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "CmsPages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "CmsPages",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "Categories",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "Categories",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "Categories",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "Brands",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "Brands",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "Brands",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DataOrigin",
                table: "Banners",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemProtected",
                table: "Banners",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "SeedBatchId",
                table: "Banners",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SeedBatches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SeedVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    BatchName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SeededAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PurgedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PurgedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    IsPurged = table.Column<bool>(type: "bit", nullable: false),
                    ItemCount = table.Column<int>(type: "int", nullable: false),
                    MetadataJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    LastModifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeedBatches", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StoreBootstrapStates",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ActiveSeedBatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SeedVersion = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    SeededAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PurgedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PurgedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    SetupStatus = table.Column<int>(type: "int", nullable: false),
                    ActiveStep = table.Column<int>(type: "int", nullable: false),
                    CompletedStepsJson = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    StoreSettingsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    LastModifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoreBootstrapStates", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SeedBatches");

            migrationBuilder.DropTable(
                name: "StoreBootstrapStates");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "Warehouses");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "Warehouses");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "Warehouses");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "ShippingMethods");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "ShippingMethods");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "ShippingMethods");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "PromotionCampaigns");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "PromotionCampaigns");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "PromotionCampaigns");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "ProductVariants");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "ProductVariants");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "ProductVariants");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "ProductImages");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "ProductImages");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "ProductImages");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "HomeSections");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "HomeSections");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "HomeSections");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "Coupons");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "Coupons");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "Coupons");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "CmsPages");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "CmsPages");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "CmsPages");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "Categories");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "Brands");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "Brands");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "Brands");

            migrationBuilder.DropColumn(
                name: "DataOrigin",
                table: "Banners");

            migrationBuilder.DropColumn(
                name: "IsSystemProtected",
                table: "Banners");

            migrationBuilder.DropColumn(
                name: "SeedBatchId",
                table: "Banners");
        }
    }
}
