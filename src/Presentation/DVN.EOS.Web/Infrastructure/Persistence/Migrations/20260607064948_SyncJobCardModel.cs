using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DVN.EOS.Web.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SyncJobCardModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Columns already added directly via SQL before this migration was generated.
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Department",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "DustWeightGrams",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "FindingQuantity",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "FindingWeightGrams",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "IssueQuantity",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "IssueWeightGrams",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "LossWeightGrams",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "QCOkWeightGrams",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "QCRejectWeightGrams",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "ReceivedDate",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "ScrapWeightGrams",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "StoneQuantity",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "StoneWeightCarats",
                schema: "mes",
                table: "JobCards");

            migrationBuilder.DropColumn(
                name: "WorkerName",
                schema: "mes",
                table: "JobCards");
        }
    }
}
