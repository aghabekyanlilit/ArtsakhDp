using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMessageAttemptsLockoutEnd : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "MessageAttemptsLockoutEnd",
                table: "AspNetUsers",
                type: "timestamp without time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MessageAttemptsLockoutEnd",
                table: "AspNetUsers");
        }
    }
}
