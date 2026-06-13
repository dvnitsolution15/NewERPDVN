using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DVNInquiryImageSpecId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SpecId",
                schema: "sales",
                table: "InquiryImages",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_InquiryImages_SpecId",
                schema: "sales",
                table: "InquiryImages",
                column: "SpecId");

            migrationBuilder.AddForeignKey(
                name: "FK_InquiryImages_InquirySpecs_SpecId",
                schema: "sales",
                table: "InquiryImages",
                column: "SpecId",
                principalSchema: "sales",
                principalTable: "InquirySpecs",
                principalColumn: "SpecId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InquiryImages_InquirySpecs_SpecId",
                schema: "sales",
                table: "InquiryImages");

            migrationBuilder.DropIndex(
                name: "IX_InquiryImages_SpecId",
                schema: "sales",
                table: "InquiryImages");

            migrationBuilder.DropColumn(
                name: "SpecId",
                schema: "sales",
                table: "InquiryImages");
        }
    }
}
