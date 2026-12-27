using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Methi.Services.Ordering.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCancellations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AdminReason",
                table: "Orders",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CancelledByAdminId",
                table: "Orders",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PaymentRefundedAt",
                table: "Orders",
                type: "datetimeoffset",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AdminReason",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "CancelledByAdminId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "PaymentRefundedAt",
                table: "Orders");
        }
    }
}
