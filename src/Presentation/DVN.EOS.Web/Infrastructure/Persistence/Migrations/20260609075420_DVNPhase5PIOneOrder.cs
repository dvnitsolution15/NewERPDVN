using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DVNPhase5PIOneOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Remove duplicate orders (per PIId), keeping the earliest one per PI
            migrationBuilder.Sql(@"
                DELETE ol FROM [sales].[OrderLines] ol
                WHERE ol.[DvnOrderId] NOT IN (
                    SELECT MIN([DvnOrderId]) FROM [sales].[Orders] GROUP BY [PIId]
                );
                DELETE FROM [sales].[Orders]
                WHERE [DvnOrderId] NOT IN (
                    SELECT MIN([DvnOrderId]) FROM [sales].[Orders] GROUP BY [PIId]
                );
            ");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_PIId",
                schema: "sales",
                table: "Orders",
                column: "PIId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Orders_PIId",
                schema: "sales",
                table: "Orders");
        }
    }
}
