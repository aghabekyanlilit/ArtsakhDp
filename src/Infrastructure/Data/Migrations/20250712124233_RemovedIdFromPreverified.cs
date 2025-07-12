using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemovedIdFromPreverified : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_PreverifiedSocialCards",
                table: "PreverifiedSocialCards");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "PreverifiedSocialCards");

            migrationBuilder.AlterColumn<string>(
                name: "SocialCard",
                table: "PreverifiedSocialCards",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddPrimaryKey(
                name: "PK_PreverifiedSocialCards",
                table: "PreverifiedSocialCards",
                column: "SocialCard");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_PreverifiedSocialCards",
                table: "PreverifiedSocialCards");

            migrationBuilder.AlterColumn<string>(
                name: "SocialCard",
                table: "PreverifiedSocialCards",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(10)",
                oldMaxLength: 10);

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "PreverifiedSocialCards",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddPrimaryKey(
                name: "PK_PreverifiedSocialCards",
                table: "PreverifiedSocialCards",
                column: "Id");
        }
    }
}
