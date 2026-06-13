using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DVNInventoryPhase1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "CurrentWeightGrams",
                schema: "inventory",
                table: "StockBalances",
                type: "decimal(14,4)",
                precision: 14,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(12,4)",
                oldPrecision: 12,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "CurrentQty",
                schema: "inventory",
                table: "StockBalances",
                type: "decimal(14,4)",
                precision: 14,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(12,4)",
                oldPrecision: 12,
                oldScale: 4);

            migrationBuilder.AddColumn<decimal>(
                name: "CurrentPureGrams",
                schema: "inventory",
                table: "StockBalances",
                type: "decimal(14,4)",
                precision: 14,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CurrentWeightCarats",
                schema: "inventory",
                table: "StockBalances",
                type: "decimal(14,4)",
                precision: 14,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReservedPureGrams",
                schema: "inventory",
                table: "StockBalances",
                type: "decimal(14,4)",
                precision: 14,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReservedQty",
                schema: "inventory",
                table: "StockBalances",
                type: "decimal(14,4)",
                precision: 14,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReservedWeightCarats",
                schema: "inventory",
                table: "StockBalances",
                type: "decimal(14,4)",
                precision: 14,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "ReservedWeightGrams",
                schema: "inventory",
                table: "StockBalances",
                type: "decimal(14,4)",
                precision: 14,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "inventory",
                table: "StockBalances",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<long>(
                name: "LotId",
                schema: "metal",
                table: "MetalLedgerEntries",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PieceCount",
                schema: "metal",
                table: "MetalLedgerEntries",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BaseUnit",
                schema: "inventory",
                table: "InventoryItems",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValueSql: "'Piece'");

            migrationBuilder.AddColumn<int>(
                name: "ClarityId",
                schema: "inventory",
                table: "InventoryItems",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ColorId",
                schema: "inventory",
                table: "InventoryItems",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CostUnit",
                schema: "inventory",
                table: "InventoryItems",
                type: "nvarchar(15)",
                maxLength: 15,
                nullable: false,
                defaultValueSql: "'PerPiece'");

            migrationBuilder.AddColumn<Guid>(
                name: "DesignId",
                schema: "inventory",
                table: "InventoryItems",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "FinenessPpM",
                schema: "inventory",
                table: "InventoryItems",
                type: "decimal(6,1)",
                precision: 6,
                scale: 1,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ItemType",
                schema: "inventory",
                table: "InventoryItems",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: false,
                defaultValueSql: "'Consumable'");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                schema: "inventory",
                table: "InventoryItems",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<int>(
                name: "ShapeId",
                schema: "inventory",
                table: "InventoryItems",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SizeId",
                schema: "inventory",
                table: "InventoryItems",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StoneId",
                schema: "inventory",
                table: "InventoryItems",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "GoodsReceiptNotes",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GRNNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    POId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VendorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GRNDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    InspectionResult = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    QualityInspectionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    PostedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PostedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoodsReceiptNotes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InventoryLots",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ReceiptDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    VendorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GRNId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    GRNLineId = table.Column<int>(type: "int", nullable: true),
                    QtyReceived = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    WeightGramsReceived = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    WeightCaratsReceived = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    RemainingQty = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    RemainingWeightGrams = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    RemainingWeightCarats = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CostUnit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryLots", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InventoryReservations",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LotId = table.Column<long>(type: "bigint", nullable: true),
                    SalesOrderId = table.Column<int>(type: "int", nullable: false),
                    SalesOrderLineId = table.Column<int>(type: "int", nullable: false),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReservedQty = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    ReservedWeightGrams = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    ReservedWeightCarats = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    ReservedPureGrams = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReservedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReservedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IssuedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IssuedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReleasedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ReleasedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryReservations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PILineAnnexures",
                schema: "costing",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PILineId = table.Column<int>(type: "int", nullable: false),
                    PIId = table.Column<int>(type: "int", nullable: false),
                    ComponentType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    GrossWeightGrams = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: true),
                    FinenessPpM = table.Column<decimal>(type: "decimal(6,1)", precision: 6, scale: 1, nullable: true),
                    PureWeightGrams = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: true),
                    Pieces = table.Column<int>(type: "int", nullable: true),
                    WeightCarats = table.Column<decimal>(type: "decimal(10,4)", precision: 10, scale: 4, nullable: true),
                    UnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostUnit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CostCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    TotalCostPerPc = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    TotalCostForLine = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    MetalRateSnapshotId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    IncludedInCeiling = table.Column<bool>(type: "bit", nullable: false),
                    LockedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LockedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PILineAnnexures", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrders",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PONumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    VendorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PRId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Currency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ExchangeRate = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PaymentTerms = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DeliveryTerms = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ExpectedDeliveryDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TotalValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CostCeilingCheckPassed = table.Column<bool>(type: "bit", nullable: false),
                    CostCeilingOverrideBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CostCeilingOverrideAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    CostCeilingOverrideReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ApprovedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseOrders", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseRequests",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PRNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Department = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApprovedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseRequests", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StoneLedger",
                schema: "inventory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    StoneId = table.Column<int>(type: "int", nullable: false),
                    ShapeId = table.Column<int>(type: "int", nullable: false),
                    SizeId = table.Column<int>(type: "int", nullable: false),
                    ColorId = table.Column<int>(type: "int", nullable: false),
                    ClarityId = table.Column<int>(type: "int", nullable: false),
                    MovementType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Pieces = table.Column<int>(type: "int", nullable: false),
                    Carats = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    Grams = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    LotId = table.Column<long>(type: "bigint", nullable: true),
                    ReferenceType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ReferenceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    EntryAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EnteredBy = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoneLedger", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "GRNLines",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    GRNId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    POLineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ReceivedQty = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    ReceivedWeightGrams = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    ReceivedWeightCarats = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    ActualUnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostUnit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CostCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    LotId = table.Column<long>(type: "bigint", nullable: true),
                    AnnexureCeiling = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    CeilingBreached = table.Column<bool>(type: "bit", nullable: false),
                    OverrideApprovedBy = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OverrideApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    OverrideReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GRNLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GRNLines_GoodsReceiptNotes_GRNId",
                        column: x => x.GRNId,
                        principalSchema: "procurement",
                        principalTable: "GoodsReceiptNotes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseOrderLines",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    POId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PRLineId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    OrderedQty = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    OrderedWeightGrams = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    OrderedWeightCarats = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    UOM = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CostUnit = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CostCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    TotalCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ReceivedQty = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    ReceivedWeightGrams = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    LineStatus = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AnnexureCeilingValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    CeilingCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    CeilingBreached = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseOrderLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchaseOrderLines_PurchaseOrders_POId",
                        column: x => x.POId,
                        principalSchema: "procurement",
                        principalTable: "PurchaseOrders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PurchaseRequestLines",
                schema: "procurement",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PRId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    RequiredQty = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    RequiredWeightGrams = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    RequiredWeightCarats = table.Column<decimal>(type: "decimal(14,4)", precision: 14, scale: 4, nullable: false),
                    UOM = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RequiredByDate = table.Column<DateOnly>(type: "date", nullable: true),
                    SalesOrderId = table.Column<int>(type: "int", nullable: true),
                    ProductionOrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    SuggestedVendorId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    EstimatedUnitCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    CostCurrency = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PurchaseRequestLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PurchaseRequestLines_PurchaseRequests_PRId",
                        column: x => x.PRId,
                        principalSchema: "procurement",
                        principalTable: "PurchaseRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryItems_TenantId_ItemType",
                schema: "inventory",
                table: "InventoryItems",
                columns: new[] { "TenantId", "ItemType" });

            migrationBuilder.CreateIndex(
                name: "IX_GoodsReceiptNotes_TenantId_GRNNumber",
                schema: "procurement",
                table: "GoodsReceiptNotes",
                columns: new[] { "TenantId", "GRNNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoodsReceiptNotes_TenantId_POId",
                schema: "procurement",
                table: "GoodsReceiptNotes",
                columns: new[] { "TenantId", "POId" });

            migrationBuilder.CreateIndex(
                name: "IX_GRNLines_GRNId",
                schema: "procurement",
                table: "GRNLines",
                column: "GRNId");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryLots_TenantId_ItemId_Status",
                schema: "inventory",
                table: "InventoryLots",
                columns: new[] { "TenantId", "ItemId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryLots_TenantId_LotNumber",
                schema: "inventory",
                table: "InventoryLots",
                columns: new[] { "TenantId", "LotNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_TenantId_ItemId_Status",
                schema: "inventory",
                table: "InventoryReservations",
                columns: new[] { "TenantId", "ItemId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryReservations_TenantId_SalesOrderId_Status",
                schema: "inventory",
                table: "InventoryReservations",
                columns: new[] { "TenantId", "SalesOrderId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PILineAnnexures_PIId",
                schema: "costing",
                table: "PILineAnnexures",
                column: "PIId");

            migrationBuilder.CreateIndex(
                name: "IX_PILineAnnexures_PILineId",
                schema: "costing",
                table: "PILineAnnexures",
                column: "PILineId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrderLines_POId",
                schema: "procurement",
                table: "PurchaseOrderLines",
                column: "POId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_TenantId_PONumber",
                schema: "procurement",
                table: "PurchaseOrders",
                columns: new[] { "TenantId", "PONumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseOrders_TenantId_Status",
                schema: "procurement",
                table: "PurchaseOrders",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseRequestLines_PRId",
                schema: "procurement",
                table: "PurchaseRequestLines",
                column: "PRId");

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseRequests_TenantId_PRNumber",
                schema: "procurement",
                table: "PurchaseRequests",
                columns: new[] { "TenantId", "PRNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PurchaseRequests_TenantId_Status",
                schema: "procurement",
                table: "PurchaseRequests",
                columns: new[] { "TenantId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_StoneLedger_TenantId_ReferenceType_ReferenceId",
                schema: "inventory",
                table: "StoneLedger",
                columns: new[] { "TenantId", "ReferenceType", "ReferenceId" });

            migrationBuilder.CreateIndex(
                name: "IX_StoneLedger_TenantId_StoneId_ShapeId_SizeId_ColorId_ClarityId_EntryAt",
                schema: "inventory",
                table: "StoneLedger",
                columns: new[] { "TenantId", "StoneId", "ShapeId", "SizeId", "ColorId", "ClarityId", "EntryAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GRNLines",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "InventoryLots",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "InventoryReservations",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "PILineAnnexures",
                schema: "costing");

            migrationBuilder.DropTable(
                name: "PurchaseOrderLines",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "PurchaseRequestLines",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "StoneLedger",
                schema: "inventory");

            migrationBuilder.DropTable(
                name: "GoodsReceiptNotes",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "PurchaseOrders",
                schema: "procurement");

            migrationBuilder.DropTable(
                name: "PurchaseRequests",
                schema: "procurement");

            migrationBuilder.DropIndex(
                name: "IX_InventoryItems_TenantId_ItemType",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "CurrentPureGrams",
                schema: "inventory",
                table: "StockBalances");

            migrationBuilder.DropColumn(
                name: "CurrentWeightCarats",
                schema: "inventory",
                table: "StockBalances");

            migrationBuilder.DropColumn(
                name: "ReservedPureGrams",
                schema: "inventory",
                table: "StockBalances");

            migrationBuilder.DropColumn(
                name: "ReservedQty",
                schema: "inventory",
                table: "StockBalances");

            migrationBuilder.DropColumn(
                name: "ReservedWeightCarats",
                schema: "inventory",
                table: "StockBalances");

            migrationBuilder.DropColumn(
                name: "ReservedWeightGrams",
                schema: "inventory",
                table: "StockBalances");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                schema: "inventory",
                table: "StockBalances");

            migrationBuilder.DropColumn(
                name: "LotId",
                schema: "metal",
                table: "MetalLedgerEntries");

            migrationBuilder.DropColumn(
                name: "PieceCount",
                schema: "metal",
                table: "MetalLedgerEntries");

            migrationBuilder.DropColumn(
                name: "BaseUnit",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "ClarityId",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "ColorId",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "CostUnit",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "DesignId",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "FinenessPpM",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "ItemType",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "ShapeId",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "SizeId",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "StoneId",
                schema: "inventory",
                table: "InventoryItems");

            migrationBuilder.AlterColumn<decimal>(
                name: "CurrentWeightGrams",
                schema: "inventory",
                table: "StockBalances",
                type: "decimal(12,4)",
                precision: 12,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(14,4)",
                oldPrecision: 14,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "CurrentQty",
                schema: "inventory",
                table: "StockBalances",
                type: "decimal(12,4)",
                precision: 12,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(14,4)",
                oldPrecision: 14,
                oldScale: 4);
        }
    }
}
