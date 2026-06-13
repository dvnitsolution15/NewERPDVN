using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DVNDesignMasterPhase1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── Step 1: Drop all old plm.* dependent tables ───────────
            migrationBuilder.DropTable(name: "BOMLines",              schema: "plm");
            migrationBuilder.DropTable(name: "CADFiles",              schema: "plm");
            migrationBuilder.DropTable(name: "CollectionDesigns",     schema: "plm");
            migrationBuilder.DropTable(name: "DesignRequests",        schema: "plm");
            migrationBuilder.DropTable(name: "DesignVersions",        schema: "plm");
            migrationBuilder.DropTable(name: "MoldMaintenanceRecords",schema: "plm");
            migrationBuilder.DropTable(name: "DesignBOMs",            schema: "plm");
            migrationBuilder.DropTable(name: "Collections",           schema: "plm");
            migrationBuilder.DropTable(name: "Molds",                 schema: "plm");

            // ── Step 2: Drop old plm.Designs table (with string Status) ──
            migrationBuilder.DropTable(name: "Designs", schema: "plm");

            // ── Step 3: Create design schema and new tables ───────────
            migrationBuilder.EnsureSchema(name: "design");

            migrationBuilder.CreateTable(
                name: "Designs",
                schema: "design",
                columns: table => new
                {
                    Id             = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SKUNumber      = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TenantId       = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status         = table.Column<int>(type: "int", nullable: false),
                    CategoryId     = table.Column<int>(type: "int", nullable: false),
                    CategoryName   = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SubcategoryId  = table.Column<int>(type: "int", nullable: false),
                    SubcategoryName= table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    WaxWeight      = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    MasterDyeNumber= table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MainTextureId  = table.Column<int>(type: "int", nullable: true),
                    MainTextureName= table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SubTextureId   = table.Column<int>(type: "int", nullable: true),
                    SubTextureName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Title          = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Description    = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Tags           = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted      = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAt      = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy      = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt      = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy      = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeletedAt      = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy      = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_Designs", x => x.Id));

            migrationBuilder.CreateTable(
                name: "DesignDimensions",
                schema: "design",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DimensionType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Size = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Width = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Height = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Thickness = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Length = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    InnerDiameter = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    OuterDiameter = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    UOM = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, defaultValue: "mm")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignDimensions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignDimensions_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "design",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DesignFindings",
                schema: "design",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FindingType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UOM = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignFindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignFindings_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "design",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DesignImages",
                schema: "design",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MediaType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    BlobUrl = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    IsMain = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    UploadedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UploadedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignImages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignImages_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "design",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DesignMetals",
                schema: "design",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MetalId = table.Column<int>(type: "int", nullable: false),
                    MetalName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    KaratId = table.Column<int>(type: "int", nullable: false),
                    KaratName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ToneId = table.Column<int>(type: "int", nullable: false),
                    ToneName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Sequence = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignMetals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignMetals_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "design",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DesignReferences",
                schema: "design",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReferenceType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ReferenceValue = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignReferences", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignReferences_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "design",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DesignStones",
                schema: "design",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StoneId = table.Column<int>(type: "int", nullable: false),
                    StoneName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ShapeId = table.Column<int>(type: "int", nullable: false),
                    ShapeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SizeId = table.Column<int>(type: "int", nullable: false),
                    SizeName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ColorId = table.Column<int>(type: "int", nullable: false),
                    ColorName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ClarityId = table.Column<int>(type: "int", nullable: false),
                    ClarityName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    IsDefault = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Sequence = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignStones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignStones_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "design",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Designs_TenantId_CategoryId_IsDeleted",
                schema: "design",
                table: "Designs",
                columns: new[] { "TenantId", "CategoryId", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_Designs_TenantId_SKUNumber",
                schema: "design",
                table: "Designs",
                columns: new[] { "TenantId", "SKUNumber" },
                unique: true,
                filter: "[IsDeleted]=0");

            migrationBuilder.CreateIndex(
                name: "IX_Designs_TenantId_Status_IsDeleted",
                schema: "design",
                table: "Designs",
                columns: new[] { "TenantId", "Status", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_DesignDimensions_DesignId_DimensionType",
                schema: "design",
                table: "DesignDimensions",
                columns: new[] { "DesignId", "DimensionType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DesignFindings_DesignId_Sequence",
                schema: "design",
                table: "DesignFindings",
                columns: new[] { "DesignId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_DesignImages_DesignId_IsMain",
                schema: "design",
                table: "DesignImages",
                columns: new[] { "DesignId", "IsMain" });

            migrationBuilder.CreateIndex(
                name: "IX_DesignMetals_DesignId_Sequence",
                schema: "design",
                table: "DesignMetals",
                columns: new[] { "DesignId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_DesignReferences_DesignId_ReferenceType",
                schema: "design",
                table: "DesignReferences",
                columns: new[] { "DesignId", "ReferenceType" });

            migrationBuilder.CreateIndex(
                name: "IX_DesignStones_DesignId_Sequence",
                schema: "design",
                table: "DesignStones",
                columns: new[] { "DesignId", "Sequence" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DesignDimensions",
                schema: "design");

            migrationBuilder.DropTable(
                name: "DesignFindings",
                schema: "design");

            migrationBuilder.DropTable(
                name: "DesignImages",
                schema: "design");

            migrationBuilder.DropTable(
                name: "DesignMetals",
                schema: "design");

            migrationBuilder.DropTable(
                name: "DesignReferences",
                schema: "design");

            migrationBuilder.DropTable(
                name: "DesignStones",
                schema: "design");

            migrationBuilder.DropIndex(
                name: "IX_Designs_TenantId_CategoryId_IsDeleted",
                schema: "design",
                table: "Designs");

            migrationBuilder.DropIndex(
                name: "IX_Designs_TenantId_SKUNumber",
                schema: "design",
                table: "Designs");

            migrationBuilder.DropIndex(
                name: "IX_Designs_TenantId_Status_IsDeleted",
                schema: "design",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                schema: "design",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "Description",
                schema: "design",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "MainTextureId",
                schema: "design",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "SKUNumber",
                schema: "design",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "SubTextureId",
                schema: "design",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "SubcategoryName",
                schema: "design",
                table: "Designs");

            migrationBuilder.DropColumn(
                name: "WaxWeight",
                schema: "design",
                table: "Designs");

            migrationBuilder.EnsureSchema(
                name: "plm");

            migrationBuilder.RenameTable(
                name: "Designs",
                schema: "design",
                newName: "Designs",
                newSchema: "plm");

            migrationBuilder.RenameColumn(
                name: "SubcategoryId",
                schema: "plm",
                table: "Designs",
                newName: "CurrentVersion");

            migrationBuilder.RenameColumn(
                name: "SubTextureName",
                schema: "plm",
                table: "Designs",
                newName: "SubCategory");

            migrationBuilder.RenameColumn(
                name: "MasterDyeNumber",
                schema: "plm",
                table: "Designs",
                newName: "StoneType");

            migrationBuilder.RenameColumn(
                name: "MainTextureName",
                schema: "plm",
                table: "Designs",
                newName: "StoneShape");

            migrationBuilder.RenameColumn(
                name: "CategoryName",
                schema: "plm",
                table: "Designs",
                newName: "Category");

            migrationBuilder.AlterColumn<string>(
                name: "Title",
                schema: "plm",
                table: "Designs",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(300)",
                oldMaxLength: 300,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                schema: "plm",
                table: "Designs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "DesignCode",
                schema: "plm",
                table: "Designs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<Guid>(
                name: "DesignRequestId",
                schema: "plm",
                table: "Designs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedWeightGrams",
                schema: "plm",
                table: "Designs",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ExclusiveCustomerId",
                schema: "plm",
                table: "Designs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FinishType",
                schema: "plm",
                table: "Designs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "HeightMM",
                schema: "plm",
                table: "Designs",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCustomerExclusive",
                schema: "plm",
                table: "Designs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsPublishedToPortal",
                schema: "plm",
                table: "Designs",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "Karat",
                schema: "plm",
                table: "Designs",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LengthMM",
                schema: "plm",
                table: "Designs",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MetalType",
                schema: "plm",
                table: "Designs",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PublishedAt",
                schema: "plm",
                table: "Designs",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "StoneSizeMM",
                schema: "plm",
                table: "Designs",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ThumbnailDocumentId",
                schema: "plm",
                table: "Designs",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WidthMM",
                schema: "plm",
                table: "Designs",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "CADFiles",
                schema: "plm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    FileType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OriginalFileName = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Software = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UploadedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UploadedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CADFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CADFiles_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "plm",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Collections",
                schema: "plm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CollectionName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    LaunchDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Season = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Theme = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Collections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DesignBOMs",
                schema: "plm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BOMVersion = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignBOMs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignBOMs_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "plm",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DesignRequests",
                schema: "plm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    AssignedTo = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ConvertedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ConvertedToDesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    FinishType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Karat = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    MetalType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "Normal"),
                    ProspectName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RejectionReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RequestNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RequestedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RequiredByDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Source = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Internal"),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StoneSpecification = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    TargetCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    TargetPriceMax = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    TargetPriceMin = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "DesignVersions",
                schema: "plm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ApprovedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ChangeDescription = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ChangedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ChangedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false, defaultValue: "Draft"),
                    VersionNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DesignVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_DesignVersions_Designs_DesignId",
                        column: x => x.DesignId,
                        principalSchema: "plm",
                        principalTable: "Designs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Molds",
                schema: "plm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrentShotCount = table.Column<int>(type: "int", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ExpectedLifeShots = table.Column<int>(type: "int", nullable: false),
                    FabricatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    FabricationCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    FabricationCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    FabricationDate = table.Column<DateOnly>(type: "date", nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Location = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    MaintenanceCostToDate = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Material = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MoldCode = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MoldName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PiecesPerShot = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VendorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Molds", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CollectionDesigns",
                schema: "plm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AddedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AddedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CollectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DesignId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CollectionDesigns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CollectionDesigns_Collections_CollectionId",
                        column: x => x.CollectionId,
                        principalSchema: "plm",
                        principalTable: "Collections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BOMLines",
                schema: "plm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BOMId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    EstimatedUnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Karat = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    MaterialItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    MaterialType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MetalType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    UOM = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BOMLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BOMLines_DesignBOMs_BOMId",
                        column: x => x.BOMId,
                        principalSchema: "plm",
                        principalTable: "DesignBOMs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MoldMaintenanceRecords",
                schema: "plm",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Cost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    MaintenanceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    MaintenanceType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MoldId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PerformedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ShotCountAtMaintenance = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MoldMaintenanceRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MoldMaintenanceRecords_Molds_MoldId",
                        column: x => x.MoldId,
                        principalSchema: "plm",
                        principalTable: "Molds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Designs_TenantId_Category_Status_IsDeleted",
                schema: "plm",
                table: "Designs",
                columns: new[] { "TenantId", "Category", "Status", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_Designs_TenantId_DesignCode",
                schema: "plm",
                table: "Designs",
                columns: new[] { "TenantId", "DesignCode" },
                unique: true,
                filter: "[IsDeleted]=0");

            migrationBuilder.CreateIndex(
                name: "IX_BOMLines_BOMId",
                schema: "plm",
                table: "BOMLines",
                column: "BOMId");

            migrationBuilder.CreateIndex(
                name: "IX_CADFiles_DesignId_IsCurrent_IsDeleted",
                schema: "plm",
                table: "CADFiles",
                columns: new[] { "DesignId", "IsCurrent", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_CollectionDesigns_CollectionId_DesignId",
                schema: "plm",
                table: "CollectionDesigns",
                columns: new[] { "CollectionId", "DesignId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DesignBOMs_DesignId_IsCurrent",
                schema: "plm",
                table: "DesignBOMs",
                columns: new[] { "DesignId", "IsCurrent" });

            migrationBuilder.CreateIndex(
                name: "IX_DesignRequests_TenantId_RequestNumber",
                schema: "plm",
                table: "DesignRequests",
                columns: new[] { "TenantId", "RequestNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DesignRequests_TenantId_Status_IsDeleted",
                schema: "plm",
                table: "DesignRequests",
                columns: new[] { "TenantId", "Status", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_DesignVersions_DesignId_VersionNumber",
                schema: "plm",
                table: "DesignVersions",
                columns: new[] { "DesignId", "VersionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MoldMaintenanceRecords_MoldId",
                schema: "plm",
                table: "MoldMaintenanceRecords",
                column: "MoldId");

            migrationBuilder.CreateIndex(
                name: "IX_Molds_TenantId_MoldCode",
                schema: "plm",
                table: "Molds",
                columns: new[] { "TenantId", "MoldCode" },
                unique: true,
                filter: "[IsDeleted]=0");
        }
    }
}
