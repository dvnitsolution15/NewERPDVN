using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DVNPhase4MultiQuotation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Create junction table first
            migrationBuilder.CreateTable(
                name: "PIQuotations",
                schema: "sales",
                columns: table => new
                {
                    PIId = table.Column<int>(type: "int", nullable: false),
                    QuotationId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PIQuotations", x => new { x.PIId, x.QuotationId });
                    table.ForeignKey(
                        name: "FK_PIQuotations_ProformaInvoices_PIId",
                        column: x => x.PIId,
                        principalSchema: "sales",
                        principalTable: "ProformaInvoices",
                        principalColumn: "PIId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PIQuotations_Quotations_QuotationId",
                        column: x => x.QuotationId,
                        principalSchema: "sales",
                        principalTable: "Quotations",
                        principalColumn: "QuotationId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PIQuotations_QuotationId",
                schema: "sales",
                table: "PIQuotations",
                column: "QuotationId");

            // 2. Migrate existing PI→Quotation relationships into the junction table
            migrationBuilder.Sql(@"
                INSERT INTO [sales].[PIQuotations] ([PIId], [QuotationId])
                SELECT [PIId], [QuotationId]
                FROM   [sales].[ProformaInvoices]
                WHERE  [QuotationId] > 0
                  AND  EXISTS (SELECT 1 FROM [sales].[Quotations] WHERE [QuotationId] = [ProformaInvoices].[QuotationId]);
            ");

            // 3. Now safe to drop the old column
            migrationBuilder.DropColumn(
                name: "QuotationId",
                schema: "sales",
                table: "ProformaInvoices");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PIQuotations",
                schema: "sales");

            migrationBuilder.AddColumn<int>(
                name: "QuotationId",
                schema: "sales",
                table: "ProformaInvoices",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }
    }
}
