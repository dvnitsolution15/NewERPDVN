using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DVNPhase7StoneChainFindingsCalc : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ChainCostUSD",
                schema: "sales",
                table: "QuotationLines",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "FindingsCostUSD",
                schema: "sales",
                table: "QuotationLines",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "StoneCostUSD",
                schema: "sales",
                table: "QuotationLines",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "StoneDetails",
                schema: "sales",
                table: "QuotationLines",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ChainCalcRates",
                schema: "masters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ChainType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MaterialType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    KaratLabel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    WidthMM = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false, defaultValue: 0m),
                    WeightPerCmGrams = table.Column<decimal>(type: "decimal(12,6)", precision: 12, scale: 6, nullable: false, defaultValue: 0m),
                    PricePerCmUSD = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChainCalcRates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FindingsCalcRates",
                schema: "masters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FindingsType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MaterialType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    KaratLabel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    PricePerPieceUSD = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FindingsCalcRates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StoneCalcRates",
                schema: "masters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StoneName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StoneShape = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    StoneSizeMM = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    StoneColor = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Clarity = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    WeightPerPieceCt = table.Column<decimal>(type: "decimal(12,6)", precision: 12, scale: 6, nullable: false, defaultValue: 0m),
                    PricePerCaratUSD = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    PricePerPieceUSD = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    PricingBasis = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "PerCarat"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoneCalcRates", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChainCalcRates_TenantId",
                schema: "masters",
                table: "ChainCalcRates",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_FindingsCalcRates_TenantId",
                schema: "masters",
                table: "FindingsCalcRates",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_StoneCalcRates_TenantId",
                schema: "masters",
                table: "StoneCalcRates",
                column: "TenantId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChainCalcRates",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "FindingsCalcRates",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "StoneCalcRates",
                schema: "masters");

            migrationBuilder.DropColumn(
                name: "ChainCostUSD",
                schema: "sales",
                table: "QuotationLines");

            migrationBuilder.DropColumn(
                name: "FindingsCostUSD",
                schema: "sales",
                table: "QuotationLines");

            migrationBuilder.DropColumn(
                name: "StoneCostUSD",
                schema: "sales",
                table: "QuotationLines");

            migrationBuilder.DropColumn(
                name: "StoneDetails",
                schema: "sales",
                table: "QuotationLines");
        }
    }
}
