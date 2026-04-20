using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPerChannelDeliveryState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EmailState",
                table: "UserNotifications",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "InAppState",
                table: "UserNotifications",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SmsState",
                table: "UserNotifications",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailState",
                table: "UserNotifications");

            migrationBuilder.DropColumn(
                name: "InAppState",
                table: "UserNotifications");

            migrationBuilder.DropColumn(
                name: "SmsState",
                table: "UserNotifications");
        }
    }
}
