using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orbita.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFreePlanAzureAllowance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "PlanModelAllowances",
                columns: new[] { "Id", "IsAllowed", "PlanId", "Priority", "Provider" },
                values: new object[] { 8, true, 1, 1, "AzureTranslator" });

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 1,
                column: "MonthlyCharacterLimit",
                value: 100000L);

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 2,
                column: "MonthlyCharacterLimit",
                value: 50000L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "PlanModelAllowances",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 1,
                column: "MonthlyCharacterLimit",
                value: 0L);

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: 2,
                column: "MonthlyCharacterLimit",
                value: 100000L);
        }
    }
}
