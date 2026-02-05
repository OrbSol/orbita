using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orbita.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class UpdatePricingAndProviderCaps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "AzureCredits",
                table: "TenantCreditBalances",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "DeepLCredits",
                table: "TenantCreditBalances",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "GoogleCredits",
                table: "TenantCreditBalances",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "MonthlyCharacterCap",
                table: "PlanModelAllowances",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Provider",
                table: "CreditPackPurchases",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 1,
                column: "MonthlyCharacterCap",
                value: 100000L);

            migrationBuilder.UpdateData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 2,
                column: "MonthlyCharacterCap",
                value: 400000L);

            migrationBuilder.UpdateData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 3,
                column: "MonthlyCharacterCap",
                value: 125000L);

            migrationBuilder.UpdateData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "IsAllowed", "MonthlyCharacterCap" },
                values: new object[] { false, null });

            migrationBuilder.UpdateData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 5,
                column: "MonthlyCharacterCap",
                value: 900000L);

            migrationBuilder.UpdateData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 6,
                column: "MonthlyCharacterCap",
                value: 175000L);

            migrationBuilder.UpdateData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 7,
                column: "MonthlyCharacterCap",
                value: 50000L);

            migrationBuilder.UpdateData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 8,
                column: "MonthlyCharacterCap",
                value: 15000L);

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "MonthlyCharacterLimit", "MonthlyPriceUsd" },
                values: new object[] { 100000L, 3.99m });

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "MonthlyCharacterLimit", "MonthlyPriceUsd" },
                values: new object[] { 400000L, 11.99m });

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "MonthlyCharacterLimit", "MonthlyPriceUsd" },
                values: new object[] { 900000L, 19.99m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AzureCredits",
                table: "TenantCreditBalances");

            migrationBuilder.DropColumn(
                name: "DeepLCredits",
                table: "TenantCreditBalances");

            migrationBuilder.DropColumn(
                name: "GoogleCredits",
                table: "TenantCreditBalances");

            migrationBuilder.DropColumn(
                name: "MonthlyCharacterCap",
                table: "PlanModelAllowances");

            migrationBuilder.DropColumn(
                name: "Provider",
                table: "CreditPackPurchases");

            migrationBuilder.UpdateData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 4,
                column: "IsAllowed",
                value: true);

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "MonthlyCharacterLimit", "MonthlyPriceUsd" },
                values: new object[] { 50000L, 9.99m });

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "MonthlyCharacterLimit", "MonthlyPriceUsd" },
                values: new object[] { 500000L, 29.99m });

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "MonthlyCharacterLimit", "MonthlyPriceUsd" },
                values: new object[] { 2000000L, 79.99m });
        }
    }
}
