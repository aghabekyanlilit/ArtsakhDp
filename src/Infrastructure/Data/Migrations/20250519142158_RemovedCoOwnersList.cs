using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemovedCoOwnersList : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_People_Buildings_BuildingId",
                table: "People");

            migrationBuilder.DropForeignKey(
                name: "FK_People_Lands_LandId",
                table: "People");

            migrationBuilder.DropForeignKey(
                name: "FK_People_LegalPeople_LegalPersonId",
                table: "People");

            migrationBuilder.DropForeignKey(
                name: "FK_People_MovableProperties_MovablePropertyId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_BuildingId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_LandId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_LegalPersonId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_MovablePropertyId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "BuildingId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "LandId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "LegalPersonId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "MovablePropertyId",
                table: "People");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BuildingId",
                table: "People",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LandId",
                table: "People",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LegalPersonId",
                table: "People",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MovablePropertyId",
                table: "People",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_People_BuildingId",
                table: "People",
                column: "BuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_People_LandId",
                table: "People",
                column: "LandId");

            migrationBuilder.CreateIndex(
                name: "IX_People_LegalPersonId",
                table: "People",
                column: "LegalPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_People_MovablePropertyId",
                table: "People",
                column: "MovablePropertyId");

            migrationBuilder.AddForeignKey(
                name: "FK_People_Buildings_BuildingId",
                table: "People",
                column: "BuildingId",
                principalTable: "Buildings",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_People_Lands_LandId",
                table: "People",
                column: "LandId",
                principalTable: "Lands",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_People_LegalPeople_LegalPersonId",
                table: "People",
                column: "LegalPersonId",
                principalTable: "LegalPeople",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_People_MovableProperties_MovablePropertyId",
                table: "People",
                column: "MovablePropertyId",
                principalTable: "MovableProperties",
                principalColumn: "Id");
        }
    }
}
