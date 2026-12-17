using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Shop.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSmsIrSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "NotificationTemplates",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ExpectedParameters",
                table: "NotificationTemplates",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ExternalTemplateId",
                table: "NotificationTemplates",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Provider",
                table: "NotificationTemplates",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SendType",
                table: "NotificationTemplates",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "Cost",
                table: "NotificationLogs",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                table: "NotificationLogs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MessageId",
                table: "NotificationLogs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OrderId",
                table: "NotificationLogs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PayloadJson",
                table: "NotificationLogs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Provider",
                table: "NotificationLogs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RequestedAtUtc",
                table: "NotificationLogs",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "RetryCount",
                table: "NotificationLogs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "NotificationLogs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "SmsConfigurations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProviderName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    ApiKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LineNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BaseUrl = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    TimeoutSeconds = table.Column<int>(type: "int", nullable: false),
                    IsSandbox = table.Column<bool>(type: "bit", nullable: false),
                    DailyLimit = table.Column<int>(type: "int", nullable: false),
                    OtpCooldownSeconds = table.Column<int>(type: "int", nullable: false),
                    LastTestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastTestSuccess = table.Column<bool>(type: "bit", nullable: true),
                    LastTestMessage = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastSentAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastSentStatus = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    LastModifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastModifiedBy = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SmsConfigurations", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationLogs_IdempotencyKey",
                table: "NotificationLogs",
                column: "IdempotencyKey");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationLogs_OrderId",
                table: "NotificationLogs",
                column: "OrderId");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationLogs_Recipient",
                table: "NotificationLogs",
                column: "Recipient");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationLogs_Status",
                table: "NotificationLogs",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SmsConfigurations");

            migrationBuilder.DropIndex(
                name: "IX_NotificationLogs_IdempotencyKey",
                table: "NotificationLogs");

            migrationBuilder.DropIndex(
                name: "IX_NotificationLogs_OrderId",
                table: "NotificationLogs");

            migrationBuilder.DropIndex(
                name: "IX_NotificationLogs_Recipient",
                table: "NotificationLogs");

            migrationBuilder.DropIndex(
                name: "IX_NotificationLogs_Status",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "NotificationTemplates");

            migrationBuilder.DropColumn(
                name: "ExpectedParameters",
                table: "NotificationTemplates");

            migrationBuilder.DropColumn(
                name: "ExternalTemplateId",
                table: "NotificationTemplates");

            migrationBuilder.DropColumn(
                name: "Provider",
                table: "NotificationTemplates");

            migrationBuilder.DropColumn(
                name: "SendType",
                table: "NotificationTemplates");

            migrationBuilder.DropColumn(
                name: "Cost",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "MessageId",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "OrderId",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "PayloadJson",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "Provider",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "RequestedAtUtc",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "RetryCount",
                table: "NotificationLogs");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "NotificationLogs");
        }
    }
}
