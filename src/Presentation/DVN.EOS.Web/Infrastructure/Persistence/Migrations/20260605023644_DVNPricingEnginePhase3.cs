using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DVNPricingEnginePhase3 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LabourRates",
                schema: "masters",
                columns: table => new
                {
                    RateId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    MetalId = table.Column<int>(type: "int", nullable: false),
                    KaratId = table.Column<int>(type: "int", nullable: false),
                    ProcessId = table.Column<int>(type: "int", nullable: false, defaultValue: 13),
                    CombinationId = table.Column<int>(type: "int", nullable: false, defaultValue: 19),
                    DomainId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    GradeId = table.Column<int>(type: "int", nullable: false),
                    LabourBasis = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    PerGramRate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    PerPieceRate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabourRates", x => x.RateId);
                });

            migrationBuilder.CreateTable(
                name: "LabourTypes",
                schema: "masters",
                columns: table => new
                {
                    LabourTypeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    LabourBasis = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LabourTypes", x => x.LabourTypeId);
                    table.ForeignKey(
                        name: "FK_LabourTypes_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalSchema: "masters",
                        principalTable: "Categories",
                        principalColumn: "CategoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MarginRates",
                schema: "masters",
                columns: table => new
                {
                    MarginId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DomainId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    GradeId = table.Column<int>(type: "int", nullable: false),
                    MarginBasis = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Percent"),
                    MarginValue = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarginRates", x => x.MarginId);
                });

            migrationBuilder.CreateTable(
                name: "PackingRates",
                schema: "masters",
                columns: table => new
                {
                    PackingRateId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    DomainId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    PricePerPieceINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PackingRates", x => x.PackingRateId);
                });

            migrationBuilder.CreateTable(
                name: "PlatingRates",
                schema: "masters",
                columns: table => new
                {
                    PlatingRateId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MetalId = table.Column<int>(type: "int", nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    WidthFromMM = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false, defaultValue: 0m),
                    WidthToMM = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false, defaultValue: 999m),
                    OverlayPatternId = table.Column<int>(type: "int", nullable: false, defaultValue: 2),
                    SubPatternId = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                    DomainId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    PricePerPieceINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    PricePerGramINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false, defaultValue: 0m),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlatingRates", x => x.PlatingRateId);
                });

            migrationBuilder.CreateTable(
                name: "ProductionProcesses",
                schema: "masters",
                columns: table => new
                {
                    ProcessId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProcessCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionProcesses", x => x.ProcessId);
                });

            migrationBuilder.CreateTable(
                name: "SettingCharges",
                schema: "masters",
                columns: table => new
                {
                    ChargeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DomainId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    ProcessId = table.Column<int>(type: "int", nullable: false, defaultValue: 13),
                    StoneShapeId = table.Column<int>(type: "int", nullable: false),
                    StoneId = table.Column<int>(type: "int", nullable: false),
                    SizeFromMM = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    SizeToMM = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    GradeId = table.Column<int>(type: "int", nullable: false),
                    ChargePerStoneINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SettingCharges", x => x.ChargeId);
                });

            migrationBuilder.CreateTable(
                name: "WebPriceMaster",
                schema: "masters",
                columns: table => new
                {
                    WebPriceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DomainId = table.Column<int>(type: "int", nullable: false),
                    GradeId = table.Column<int>(type: "int", nullable: false),
                    MetalId = table.Column<int>(type: "int", nullable: false),
                    KaratId = table.Column<int>(type: "int", nullable: false),
                    ToneId = table.Column<int>(type: "int", nullable: true),
                    MetalWeightGrams = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    MetalPriceINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    StonePriceINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    SettingChargesINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    LabourPriceINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PlatingPriceINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PackingPriceINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalCostINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    MarginPct = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false),
                    MarginAmtINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    FinalPriceINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    FinalPriceUSD = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    DollarRateUsed = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    KitcoRateUsed = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RateDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CalculatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebPriceMaster", x => x.WebPriceId);
                });

            migrationBuilder.CreateTable(
                name: "ProductionCombinations",
                schema: "masters",
                columns: table => new
                {
                    CombinationId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProcessId = table.Column<int>(type: "int", nullable: false),
                    CombinationName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionCombinations", x => x.CombinationId);
                    table.ForeignKey(
                        name: "FK_ProductionCombinations_ProductionProcesses_ProcessId",
                        column: x => x.ProcessId,
                        principalSchema: "masters",
                        principalTable: "ProductionProcesses",
                        principalColumn: "ProcessId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WebPriceStoneDetails",
                schema: "masters",
                columns: table => new
                {
                    DetailId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WebPriceId = table.Column<int>(type: "int", nullable: false),
                    StoneId = table.Column<int>(type: "int", nullable: false),
                    ShapeId = table.Column<int>(type: "int", nullable: false),
                    SizeId = table.Column<int>(type: "int", nullable: false),
                    ColorId = table.Column<int>(type: "int", nullable: false),
                    ClarityId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PricePerPieceINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalPriceINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    SettingChargeINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebPriceStoneDetails", x => x.DetailId);
                    table.ForeignKey(
                        name: "FK_WebPriceStoneDetails_WebPriceMaster_WebPriceId",
                        column: x => x.WebPriceId,
                        principalSchema: "masters",
                        principalTable: "WebPriceMaster",
                        principalColumn: "WebPriceId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LabourRates_CategoryId_MetalId_KaratId_GradeId_DomainId_ProcessId",
                schema: "masters",
                table: "LabourRates",
                columns: new[] { "CategoryId", "MetalId", "KaratId", "GradeId", "DomainId", "ProcessId" },
                filter: "[IsActive]=1");

            migrationBuilder.CreateIndex(
                name: "IX_LabourTypes_CategoryId",
                schema: "masters",
                table: "LabourTypes",
                column: "CategoryId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarginRates_DomainId_GradeId",
                schema: "masters",
                table: "MarginRates",
                columns: new[] { "DomainId", "GradeId" },
                filter: "[IsActive]=1");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCombinations_ProcessId",
                schema: "masters",
                table: "ProductionCombinations",
                column: "ProcessId");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionProcesses_ProcessCode",
                schema: "masters",
                table: "ProductionProcesses",
                column: "ProcessCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WebPriceMaster_DesignId_DomainId_GradeId_MetalId_KaratId",
                schema: "masters",
                table: "WebPriceMaster",
                columns: new[] { "DesignId", "DomainId", "GradeId", "MetalId", "KaratId" },
                unique: true,
                filter: "[IsActive]=1");

            migrationBuilder.CreateIndex(
                name: "IX_WebPriceStoneDetails_WebPriceId",
                schema: "masters",
                table: "WebPriceStoneDetails",
                column: "WebPriceId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LabourRates",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "LabourTypes",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "MarginRates",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "PackingRates",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "PlatingRates",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "ProductionCombinations",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "SettingCharges",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "WebPriceStoneDetails",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "ProductionProcesses",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "WebPriceMaster",
                schema: "masters");
        }
    }
}
