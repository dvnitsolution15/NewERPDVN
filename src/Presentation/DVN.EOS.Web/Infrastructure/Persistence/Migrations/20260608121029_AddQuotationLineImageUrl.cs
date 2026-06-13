using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddQuotationLineImageUrl : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                schema: "sales",
                table: "QuotationLines",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ImageUrl",
                schema: "sales",
                table: "QuotationLines");
        }
    }
}
