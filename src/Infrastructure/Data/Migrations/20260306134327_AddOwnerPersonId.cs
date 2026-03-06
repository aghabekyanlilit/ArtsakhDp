using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOwnerPersonId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "OwnerPersonId",
                table: "People",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_People_OwnerPersonId",
                table: "People",
                column: "OwnerPersonId");

            migrationBuilder.AddForeignKey(
                name: "FK_People_People_OwnerPersonId",
                table: "People",
                column: "OwnerPersonId",
                principalTable: "People",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_People_People_OwnerPersonId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_OwnerPersonId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "OwnerPersonId",
                table: "People");
        }
    }
}
