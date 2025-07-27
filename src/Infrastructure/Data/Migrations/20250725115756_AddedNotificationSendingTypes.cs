using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedNotificationSendingTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserMessages_AspNetUsers_ReceiverId",
                table: "UserMessages");

            migrationBuilder.DropForeignKey(
                name: "FK_UserNotifications_AspNetUsers_ReceiverId",
                table: "UserNotifications");

            migrationBuilder.RenameColumn(
                name: "ReceiverId",
                table: "UserNotifications",
                newName: "UserId");

            migrationBuilder.RenameIndex(
                name: "IX_UserNotifications_ReceiverId",
                table: "UserNotifications",
                newName: "IX_UserNotifications_UserId");

            migrationBuilder.RenameColumn(
                name: "ReceiverId",
                table: "UserMessages",
                newName: "UserId");

            migrationBuilder.RenameIndex(
                name: "IX_UserMessages_ReceiverId",
                table: "UserMessages",
                newName: "IX_UserMessages_UserId");

            migrationBuilder.AddColumn<ISet<string>>(
                name: "SendingTypes",
                table: "TechnicalNotifications",
                type: "text[]",
                nullable: false);

            migrationBuilder.AddColumn<ISet<string>>(
                name: "SendingTypes",
                table: "Notifications",
                type: "text[]",
                nullable: false);

            migrationBuilder.AddForeignKey(
                name: "FK_UserMessages_AspNetUsers_UserId",
                table: "UserMessages",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UserNotifications_AspNetUsers_UserId",
                table: "UserNotifications",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserMessages_AspNetUsers_UserId",
                table: "UserMessages");

            migrationBuilder.DropForeignKey(
                name: "FK_UserNotifications_AspNetUsers_UserId",
                table: "UserNotifications");

            migrationBuilder.DropColumn(
                name: "SendingTypes",
                table: "TechnicalNotifications");

            migrationBuilder.DropColumn(
                name: "SendingTypes",
                table: "Notifications");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "UserNotifications",
                newName: "ReceiverId");

            migrationBuilder.RenameIndex(
                name: "IX_UserNotifications_UserId",
                table: "UserNotifications",
                newName: "IX_UserNotifications_ReceiverId");

            migrationBuilder.RenameColumn(
                name: "UserId",
                table: "UserMessages",
                newName: "ReceiverId");

            migrationBuilder.RenameIndex(
                name: "IX_UserMessages_UserId",
                table: "UserMessages",
                newName: "IX_UserMessages_ReceiverId");

            migrationBuilder.AddForeignKey(
                name: "FK_UserMessages_AspNetUsers_ReceiverId",
                table: "UserMessages",
                column: "ReceiverId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_UserNotifications_AspNetUsers_ReceiverId",
                table: "UserNotifications",
                column: "ReceiverId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
