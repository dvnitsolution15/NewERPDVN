using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DVNMasterDataPhase2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "masters");

            migrationBuilder.CreateTable(
                name: "Categories",
                schema: "masters",
                columns: table => new
                {
                    CategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.CategoryId);
                });

            migrationBuilder.CreateTable(
                name: "Grades",
                schema: "masters",
                columns: table => new
                {
                    GradeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GradeCode = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: false),
                    GradeName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Grades", x => x.GradeId);
                });

            migrationBuilder.CreateTable(
                name: "Metals",
                schema: "masters",
                columns: table => new
                {
                    MetalId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MetalName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MetalCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Metals", x => x.MetalId);
                });

            migrationBuilder.CreateTable(
                name: "MetalTones",
                schema: "masters",
                columns: table => new
                {
                    ToneId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ToneName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ColorHex = table.Column<string>(type: "nvarchar(7)", maxLength: 7, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetalTones", x => x.ToneId);
                });

            migrationBuilder.CreateTable(
                name: "StoneClarity",
                schema: "masters",
                columns: table => new
                {
                    ClarityId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClarityName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoneClarity", x => x.ClarityId);
                });

            migrationBuilder.CreateTable(
                name: "StoneColors",
                schema: "masters",
                columns: table => new
                {
                    ColorId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ColorName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoneColors", x => x.ColorId);
                });

            migrationBuilder.CreateTable(
                name: "Stones",
                schema: "masters",
                columns: table => new
                {
                    StoneId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StoneName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    StoneCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Stones", x => x.StoneId);
                });

            migrationBuilder.CreateTable(
                name: "StoneShapes",
                schema: "masters",
                columns: table => new
                {
                    ShapeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShapeName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoneShapes", x => x.ShapeId);
                });

            migrationBuilder.CreateTable(
                name: "StoneSizes",
                schema: "masters",
                columns: table => new
                {
                    SizeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SizeName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SizeMM = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoneSizes", x => x.SizeId);
                });

            migrationBuilder.CreateTable(
                name: "StoneVendors",
                schema: "masters",
                columns: table => new
                {
                    VendorId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VendorName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoneVendors", x => x.VendorId);
                });

            migrationBuilder.CreateTable(
                name: "WebsiteDomains",
                schema: "masters",
                columns: table => new
                {
                    DomainId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DomainName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    DomainUrl = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    BuyingUnit = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "Pcs"),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebsiteDomains", x => x.DomainId);
                });

            migrationBuilder.CreateTable(
                name: "Subcategories",
                schema: "masters",
                columns: table => new
                {
                    SubcategoryId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    SubcategoryName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subcategories", x => x.SubcategoryId);
                    table.ForeignKey(
                        name: "FK_Subcategories_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalSchema: "masters",
                        principalTable: "Categories",
                        principalColumn: "CategoryId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MetalKarats",
                schema: "masters",
                columns: table => new
                {
                    KaratId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MetalId = table.Column<int>(type: "int", nullable: false),
                    KaratName = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    KaratValue = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetalKarats", x => x.KaratId);
                    table.ForeignKey(
                        name: "FK_MetalKarats_Metals_MetalId",
                        column: x => x.MetalId,
                        principalSchema: "masters",
                        principalTable: "Metals",
                        principalColumn: "MetalId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MetalTaxCharges",
                schema: "masters",
                columns: table => new
                {
                    TaxId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MetalId = table.Column<int>(type: "int", nullable: false),
                    DomainId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    ImportDutyPct = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false, defaultValue: 0m),
                    OctroiPct = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false, defaultValue: 0m),
                    VATPct = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false, defaultValue: 0m),
                    ExcisePct = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false, defaultValue: 0m),
                    GSTPct = table.Column<decimal>(type: "decimal(8,4)", precision: 8, scale: 4, nullable: false, defaultValue: 3.0m),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetalTaxCharges", x => x.TaxId);
                    table.ForeignKey(
                        name: "FK_MetalTaxCharges_Metals_MetalId",
                        column: x => x.MetalId,
                        principalSchema: "masters",
                        principalTable: "Metals",
                        principalColumn: "MetalId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StonePriceMaster",
                schema: "masters",
                columns: table => new
                {
                    PriceId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StoneId = table.Column<int>(type: "int", nullable: false),
                    ShapeId = table.Column<int>(type: "int", nullable: false),
                    SizeId = table.Column<int>(type: "int", nullable: false),
                    ColorId = table.Column<int>(type: "int", nullable: false),
                    ClarityId = table.Column<int>(type: "int", nullable: false),
                    VendorId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    DomainId = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    PriceCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false, defaultValue: "INR"),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StonePriceMaster", x => x.PriceId);
                    table.ForeignKey(
                        name: "FK_StonePriceMaster_StoneClarity_ClarityId",
                        column: x => x.ClarityId,
                        principalSchema: "masters",
                        principalTable: "StoneClarity",
                        principalColumn: "ClarityId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StonePriceMaster_StoneColors_ColorId",
                        column: x => x.ColorId,
                        principalSchema: "masters",
                        principalTable: "StoneColors",
                        principalColumn: "ColorId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StonePriceMaster_StoneShapes_ShapeId",
                        column: x => x.ShapeId,
                        principalSchema: "masters",
                        principalTable: "StoneShapes",
                        principalColumn: "ShapeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StonePriceMaster_StoneSizes_SizeId",
                        column: x => x.SizeId,
                        principalSchema: "masters",
                        principalTable: "StoneSizes",
                        principalColumn: "SizeId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StonePriceMaster_Stones_StoneId",
                        column: x => x.StoneId,
                        principalSchema: "masters",
                        principalTable: "Stones",
                        principalColumn: "StoneId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DailyMetalRates",
                schema: "masters",
                columns: table => new
                {
                    RateId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MetalId = table.Column<int>(type: "int", nullable: false),
                    KaratId = table.Column<int>(type: "int", nullable: false),
                    RateDate = table.Column<DateOnly>(type: "date", nullable: false),
                    KitcoRateUSD = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OunceRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false, defaultValue: 31.1035m),
                    DollarRate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    RatePerGramINR = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailyMetalRates", x => x.RateId);
                    table.ForeignKey(
                        name: "FK_DailyMetalRates_MetalKarats_KaratId",
                        column: x => x.KaratId,
                        principalSchema: "masters",
                        principalTable: "MetalKarats",
                        principalColumn: "KaratId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DailyMetalRates_Metals_MetalId",
                        column: x => x.MetalId,
                        principalSchema: "masters",
                        principalTable: "Metals",
                        principalColumn: "MetalId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MetalChartValues",
                schema: "masters",
                columns: table => new
                {
                    ChartValueId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MetalId = table.Column<int>(type: "int", nullable: false),
                    KaratId = table.Column<int>(type: "int", nullable: false),
                    ChartValue = table.Column<decimal>(type: "decimal(10,6)", precision: 10, scale: 6, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MetalChartValues", x => x.ChartValueId);
                    table.ForeignKey(
                        name: "FK_MetalChartValues_MetalKarats_KaratId",
                        column: x => x.KaratId,
                        principalSchema: "masters",
                        principalTable: "MetalKarats",
                        principalColumn: "KaratId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MetalChartValues_Metals_MetalId",
                        column: x => x.MetalId,
                        principalSchema: "masters",
                        principalTable: "Metals",
                        principalColumn: "MetalId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Categories_CategoryName",
                schema: "masters",
                table: "Categories",
                column: "CategoryName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DailyMetalRates_KaratId",
                schema: "masters",
                table: "DailyMetalRates",
                column: "KaratId");

            migrationBuilder.CreateIndex(
                name: "IX_DailyMetalRates_MetalId_KaratId_RateDate",
                schema: "masters",
                table: "DailyMetalRates",
                columns: new[] { "MetalId", "KaratId", "RateDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Grades_GradeCode",
                schema: "masters",
                table: "Grades",
                column: "GradeCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MetalChartValues_KaratId",
                schema: "masters",
                table: "MetalChartValues",
                column: "KaratId");

            migrationBuilder.CreateIndex(
                name: "IX_MetalChartValues_MetalId_KaratId",
                schema: "masters",
                table: "MetalChartValues",
                columns: new[] { "MetalId", "KaratId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MetalKarats_MetalId",
                schema: "masters",
                table: "MetalKarats",
                column: "MetalId");

            migrationBuilder.CreateIndex(
                name: "IX_Metals_MetalCode",
                schema: "masters",
                table: "Metals",
                column: "MetalCode",
                unique: true,
                filter: "[MetalCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MetalTaxCharges_MetalId",
                schema: "masters",
                table: "MetalTaxCharges",
                column: "MetalId");

            migrationBuilder.CreateIndex(
                name: "IX_StonePriceMaster_ClarityId",
                schema: "masters",
                table: "StonePriceMaster",
                column: "ClarityId");

            migrationBuilder.CreateIndex(
                name: "IX_StonePriceMaster_ColorId",
                schema: "masters",
                table: "StonePriceMaster",
                column: "ColorId");

            migrationBuilder.CreateIndex(
                name: "IX_StonePriceMaster_ShapeId",
                schema: "masters",
                table: "StonePriceMaster",
                column: "ShapeId");

            migrationBuilder.CreateIndex(
                name: "IX_StonePriceMaster_SizeId",
                schema: "masters",
                table: "StonePriceMaster",
                column: "SizeId");

            migrationBuilder.CreateIndex(
                name: "IX_StonePriceMaster_StoneId_ShapeId_SizeId_ColorId_ClarityId_VendorId_DomainId",
                schema: "masters",
                table: "StonePriceMaster",
                columns: new[] { "StoneId", "ShapeId", "SizeId", "ColorId", "ClarityId", "VendorId", "DomainId" },
                unique: true,
                filter: "[IsActive]=1");

            migrationBuilder.CreateIndex(
                name: "IX_Stones_StoneCode",
                schema: "masters",
                table: "Stones",
                column: "StoneCode",
                unique: true,
                filter: "[StoneCode] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Subcategories_CategoryId_SubcategoryName",
                schema: "masters",
                table: "Subcategories",
                columns: new[] { "CategoryId", "SubcategoryName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DailyMetalRates",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "Grades",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "MetalChartValues",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "MetalTaxCharges",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "MetalTones",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "StonePriceMaster",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "StoneVendors",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "Subcategories",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "WebsiteDomains",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "MetalKarats",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "StoneClarity",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "StoneColors",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "StoneShapes",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "StoneSizes",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "Stones",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "Categories",
                schema: "masters");

            migrationBuilder.DropTable(
                name: "Metals",
                schema: "masters");
        }
    }
}
