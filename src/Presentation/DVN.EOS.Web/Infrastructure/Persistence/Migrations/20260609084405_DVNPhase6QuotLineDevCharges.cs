using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DVNPhase6QuotLineDevCharges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "CadChargesUSD",
                schema: "sales",
                table: "QuotationLines",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CamChargesUSD",
                schema: "sales",
                table: "QuotationLines",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "FinalDieChargesUSD",
                schema: "sales",
                table: "QuotationLines",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "RubberMouldChargesUSD",
                schema: "sales",
                table: "QuotationLines",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SiliconMouldChargesUSD",
                schema: "sales",
                table: "QuotationLines",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "SilverMasterChargesUSD",
                schema: "sales",
                table: "QuotationLines",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CadChargesUSD",
                schema: "sales",
                table: "QuotationLines");

            migrationBuilder.DropColumn(
                name: "CamChargesUSD",
                schema: "sales",
                table: "QuotationLines");

            migrationBuilder.DropColumn(
                name: "FinalDieChargesUSD",
                schema: "sales",
                table: "QuotationLines");

            migrationBuilder.DropColumn(
                name: "RubberMouldChargesUSD",
                schema: "sales",
                table: "QuotationLines");

            migrationBuilder.DropColumn(
                name: "SiliconMouldChargesUSD",
                schema: "sales",
                table: "QuotationLines");

            migrationBuilder.DropColumn(
                name: "SilverMasterChargesUSD",
                schema: "sales",
                table: "QuotationLines");
        }
    }
}
