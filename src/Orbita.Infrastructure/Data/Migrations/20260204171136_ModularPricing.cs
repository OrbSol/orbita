using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Orbita.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ModularPricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TenantSubscriptions_TenantId",
                table: "TenantSubscriptions");

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Plans",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "MaxModules",
                table: "Plans",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "TenantModuleSelections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    Module = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ActivatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TenantModuleSelections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TenantModuleSelections_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "Category", "MaxModules" },
                values: new object[] { "Translation", 0 });

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Category", "IsActive", "MaxModules" },
                values: new object[] { "Translation", false, 0 });

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "Category", "IsActive", "MaxModules" },
                values: new object[] { "Translation", false, 0 });

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "Category", "IsActive", "MaxModules" },
                values: new object[] { "Translation", false, 0 });

            migrationBuilder.InsertData(
                table: "Plans",
                columns: new[] { "Id", "Category", "IsActive", "MaxModules", "MonthlyCharacterLimit", "MonthlyPriceUsd", "Name", "StripePriceId", "SupportsAutoRouting", "SupportsFallback", "Tier" },
                values: new object[,]
                {
                    { 5, "Translation", true, 0, 150000L, 4.99m, "Translate Starter", null, false, false, "Basic" },
                    { 6, "Translation", true, 0, 400000L, 9.99m, "Translate Plus", null, true, true, "Pro" },
                    { 7, "Translation", true, 0, 900000L, 14.99m, "Translate Pro", null, true, true, "Elite" },
                    { 8, "BotFeatures", true, 1, 0L, 4.99m, "Bot Starter", null, false, false, "Basic" },
                    { 9, "BotFeatures", true, 2, 0L, 9.99m, "Bot Plus", null, false, false, "Pro" },
                    { 10, "BotFeatures", true, 4, 0L, 14.99m, "Bot Pro", null, false, false, "Elite" }
                });

            migrationBuilder.InsertData(
                table: "PlanModelAllowances",
                columns: new[] { "Id", "IsAllowed", "MonthlyCharacterCap", "PlanId", "Priority", "Provider" },
                values: new object[,]
                {
                    { 9, true, 150000L, 5, 1, "AzureTranslator" },
                    { 10, true, 400000L, 6, 1, "AzureTranslator" },
                    { 11, true, 125000L, 6, 2, "GoogleCloudTranslate" },
                    { 12, true, 900000L, 7, 1, "AzureTranslator" },
                    { 13, true, 200000L, 7, 2, "GoogleCloudTranslate" },
                    { 14, true, 75000L, 7, 3, "DeepL" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_TenantSubscriptions_TenantId",
                table: "TenantSubscriptions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_TenantModuleSelections_TenantId_Module",
                table: "TenantModuleSelections",
                columns: new[] { "TenantId", "Module" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TenantModuleSelections");

            migrationBuilder.DropIndex(
                name: "IX_TenantSubscriptions_TenantId",
                table: "TenantSubscriptions");

            migrationBuilder.DeleteData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 12);

            migrationBuilder.DeleteData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 13);

            migrationBuilder.DeleteData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 14);

            migrationBuilder.DeleteData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 10);

            migrationBuilder.DeleteData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Plans");

            migrationBuilder.DropColumn(
                name: "MaxModules",
                table: "Plans");

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 2,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 3,
                column: "IsActive",
                value: true);

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 4,
                column: "IsActive",
                value: true);

            migrationBuilder.CreateIndex(
                name: "IX_TenantSubscriptions_TenantId",
                table: "TenantSubscriptions",
                column: "TenantId",
                unique: true);
        }
    }
}
