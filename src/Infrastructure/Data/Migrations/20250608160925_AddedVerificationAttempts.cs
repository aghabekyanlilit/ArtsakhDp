using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedVerificationAttempts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TempUserId",
                table: "VerificationCodes");

            migrationBuilder.DropColumn(
                name: "EmailConfirmExpireAt",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "EmailConfirmResentAt",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "EmailConfirmSentAt",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "EmailConfirmToken",
                table: "AspNetUsers");

            migrationBuilder.RenameColumn(
                name: "SmsLocksCount",
                table: "AspNetUsers",
                newName: "SmsVerificationAttempts");

            migrationBuilder.RenameColumn(
                name: "SmsLockedTill",
                table: "AspNetUsers",
                newName: "CodeLockoutEndTime");

            migrationBuilder.RenameColumn(
                name: "SmsAttemptsCount",
                table: "AspNetUsers",
                newName: "FailedCodeAttemptsLockCount");

            migrationBuilder.RenameColumn(
                name: "EmailConfirmAttemptsCount",
                table: "AspNetUsers",
                newName: "EmailVerificationAttempts");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "VerificationCodes",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "SmsVerificationAttempts",
                table: "AspNetUsers",
                newName: "SmsLocksCount");

            migrationBuilder.RenameColumn(
                name: "FailedCodeAttemptsLockCount",
                table: "AspNetUsers",
                newName: "SmsAttemptsCount");

            migrationBuilder.RenameColumn(
                name: "EmailVerificationAttempts",
                table: "AspNetUsers",
                newName: "EmailConfirmAttemptsCount");

            migrationBuilder.RenameColumn(
                name: "CodeLockoutEndTime",
                table: "AspNetUsers",
                newName: "SmsLockedTill");

            migrationBuilder.AlterColumn<string>(
                name: "UserId",
                table: "VerificationCodes",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "TempUserId",
                table: "VerificationCodes",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailConfirmExpireAt",
                table: "AspNetUsers",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailConfirmResentAt",
                table: "AspNetUsers",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailConfirmSentAt",
                table: "AspNetUsers",
                type: "timestamp without time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailConfirmToken",
                table: "AspNetUsers",
                type: "text",
                nullable: true);
        }
    }
}
