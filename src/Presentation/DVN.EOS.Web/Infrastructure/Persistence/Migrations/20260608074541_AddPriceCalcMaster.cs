using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPriceCalcMaster : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PriceCalcConfig",
                schema: "masters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GoldRate24KPerGram = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false, defaultValue: 9000m),
                    UsdRateINR = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: false, defaultValue: 84m),
                    AudRateINR = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: false, defaultValue: 55m),
                    MetalLossPct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 3m),
                    LaborLossPct = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 35m),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceCalcConfig", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PriceCalcLaborRates",
                schema: "masters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaterialType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    KaratLabel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    LaborQty3 = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    LaborQty6 = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    LaborQty15 = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    LaborQty30 = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    LaborQty60 = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    LaborQty120 = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    LaborQty240 = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceCalcLaborRates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PriceCalcMaterials",
                schema: "masters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MaterialType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    MaterialName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    KaratLabel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    KaratFactor = table.Column<decimal>(type: "decimal(8,6)", precision: 8, scale: 6, nullable: false, defaultValue: 1m),
                    UseGoldRate = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    FixedRatePerGram = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false, defaultValue: 0m),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PriceCalcMaterials", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PriceCalcConfig_TenantId",
                schema: "masters",
                table: "PriceCalcConfig",
                column: "TenantId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceCalcLaborRates_TenantId_MaterialType_KaratLabel",
                schema: "masters",
                table: "PriceCalcLaborRates",
                columns: new[] { "TenantId", "MaterialType", "KaratLabel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PriceCalcMaterials_TenantId_MaterialType_KaratLabel",
                schema: "masters",
                table: "PriceCalcMaterials",
                columns: new[] { "TenantId", "MaterialType", "KaratLabel" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PriceCalcConfig",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "PriceCalcLaborRates",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "PriceCalcMaterials",
                schema: "masters");
        }
    }
}
