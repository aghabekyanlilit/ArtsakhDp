using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedAssetsForLegalPeople : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Buildings_People_PersonId",
                table: "Buildings");

            migrationBuilder.DropForeignKey(
                name: "FK_Lands_People_PersonId",
                table: "Lands");

            migrationBuilder.DropForeignKey(
                name: "FK_MovableProperties_People_PersonId",
                table: "MovableProperties");

            migrationBuilder.AlterColumn<Guid>(
                name: "PersonId",
                table: "MovableProperties",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "LegalPersonId",
                table: "MovableProperties",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "PersonId",
                table: "Lands",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "LegalPersonId",
                table: "Lands",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "PersonId",
                table: "Buildings",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "LegalPersonId",
                table: "Buildings",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_MovableProperties_LegalPersonId",
                table: "MovableProperties",
                column: "LegalPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Lands_LegalPersonId",
                table: "Lands",
                column: "LegalPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Buildings_LegalPersonId",
                table: "Buildings",
                column: "LegalPersonId");

            migrationBuilder.AddForeignKey(
                name: "FK_Buildings_LegalPeople_LegalPersonId",
                table: "Buildings",
                column: "LegalPersonId",
                principalTable: "LegalPeople",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Buildings_People_PersonId",
                table: "Buildings",
                column: "PersonId",
                principalTable: "People",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Lands_LegalPeople_LegalPersonId",
                table: "Lands",
                column: "LegalPersonId",
                principalTable: "LegalPeople",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Lands_People_PersonId",
                table: "Lands",
                column: "PersonId",
                principalTable: "People",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MovableProperties_LegalPeople_LegalPersonId",
                table: "MovableProperties",
                column: "LegalPersonId",
                principalTable: "LegalPeople",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_MovableProperties_People_PersonId",
                table: "MovableProperties",
                column: "PersonId",
                principalTable: "People",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Buildings_LegalPeople_LegalPersonId",
                table: "Buildings");

            migrationBuilder.DropForeignKey(
                name: "FK_Buildings_People_PersonId",
                table: "Buildings");

            migrationBuilder.DropForeignKey(
                name: "FK_Lands_LegalPeople_LegalPersonId",
                table: "Lands");

            migrationBuilder.DropForeignKey(
                name: "FK_Lands_People_PersonId",
                table: "Lands");

            migrationBuilder.DropForeignKey(
                name: "FK_MovableProperties_LegalPeople_LegalPersonId",
                table: "MovableProperties");

            migrationBuilder.DropForeignKey(
                name: "FK_MovableProperties_People_PersonId",
                table: "MovableProperties");

            migrationBuilder.DropIndex(
                name: "IX_MovableProperties_LegalPersonId",
                table: "MovableProperties");

            migrationBuilder.DropIndex(
                name: "IX_Lands_LegalPersonId",
                table: "Lands");

            migrationBuilder.DropIndex(
                name: "IX_Buildings_LegalPersonId",
                table: "Buildings");

            migrationBuilder.DropColumn(
                name: "LegalPersonId",
                table: "MovableProperties");

            migrationBuilder.DropColumn(
                name: "LegalPersonId",
                table: "Lands");

            migrationBuilder.DropColumn(
                name: "LegalPersonId",
                table: "Buildings");

            migrationBuilder.AlterColumn<Guid>(
                name: "PersonId",
                table: "MovableProperties",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "PersonId",
                table: "Lands",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "PersonId",
                table: "Buildings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Buildings_People_PersonId",
                table: "Buildings",
                column: "PersonId",
                principalTable: "People",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Lands_People_PersonId",
                table: "Lands",
                column: "PersonId",
                principalTable: "People",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_MovableProperties_People_PersonId",
                table: "MovableProperties",
                column: "PersonId",
                principalTable: "People",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
