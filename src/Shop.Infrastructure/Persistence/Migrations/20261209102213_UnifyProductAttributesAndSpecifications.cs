using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UnifyProductAttributesAndSpecifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AttributeId",
                table: "ProductSpecifications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AttributeValueId",
                table: "ProductSpecifications",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DisplayOrder",
                table: "ProductAttributes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Group",
                table: "ProductAttributes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "مشخصات کلی");

            migrationBuilder.AddColumn<int>(
                name: "UsageType",
                table: "ProductAttributes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_ProductSpecifications_AttributeId",
                table: "ProductSpecifications",
                column: "AttributeId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductSpecifications_AttributeValueId",
                table: "ProductSpecifications",
                column: "AttributeValueId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductSpecifications_AttributeValues_AttributeValueId",
                table: "ProductSpecifications",
                column: "AttributeValueId",
                principalTable: "AttributeValues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductSpecifications_ProductAttributes_AttributeId",
                table: "ProductSpecifications",
                column: "AttributeId",
                principalTable: "ProductAttributes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductSpecifications_AttributeValues_AttributeValueId",
                table: "ProductSpecifications");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductSpecifications_ProductAttributes_AttributeId",
                table: "ProductSpecifications");

            migrationBuilder.DropIndex(
                name: "IX_ProductSpecifications_AttributeId",
                table: "ProductSpecifications");

            migrationBuilder.DropIndex(
                name: "IX_ProductSpecifications_AttributeValueId",
                table: "ProductSpecifications");

            migrationBuilder.DropColumn(
                name: "AttributeId",
                table: "ProductSpecifications");

            migrationBuilder.DropColumn(
                name: "AttributeValueId",
                table: "ProductSpecifications");

            migrationBuilder.DropColumn(
                name: "DisplayOrder",
                table: "ProductAttributes");

            migrationBuilder.DropColumn(
                name: "Group",
                table: "ProductAttributes");

            migrationBuilder.DropColumn(
                name: "UsageType",
                table: "ProductAttributes");
        }
    }
}
