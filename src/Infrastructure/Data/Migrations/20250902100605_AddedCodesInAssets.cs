using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedCodesInAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "VinCode",
                table: "MovableProperties",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "RegistrationNumber",
                table: "MovableProperties",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "MovableProperties",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "TaxNumber",
                table: "LegalPeople",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "RegistrationNumber",
                table: "LegalPeople",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<DateTime>(
                name: "RegistrationDate",
                table: "LegalPeople",
                type: "timestamp without time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "LegalPeople",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "CertificateNumber",
                table: "Lands",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Lands",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<string>(
                name: "CertificateNumber",
                table: "Buildings",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<string>(
                name: "Code",
                table: "Buildings",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_MovableProperties_Code",
                table: "MovableProperties",
                column: "Code",
                unique: true,
                filter: "\"Code\" != ''");

            migrationBuilder.CreateIndex(
                name: "IX_MovableProperties_RegistrationNumber",
                table: "MovableProperties",
                column: "RegistrationNumber",
                unique: true,
                filter: "\"RegistrationNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MovableProperties_VinCode",
                table: "MovableProperties",
                column: "VinCode",
                unique: true,
                filter: "\"VinCode\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LegalPeople_Code",
                table: "LegalPeople",
                column: "Code",
                unique: true,
                filter: "\"Code\" != ''");

            migrationBuilder.CreateIndex(
                name: "IX_LegalPeople_RegistrationNumber",
                table: "LegalPeople",
                column: "RegistrationNumber",
                unique: true,
                filter: "\"RegistrationNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LegalPeople_TaxNumber",
                table: "LegalPeople",
                column: "TaxNumber",
                unique: true,
                filter: "\"TaxNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Lands_CertificateNumber",
                table: "Lands",
                column: "CertificateNumber",
                unique: true,
                filter: "\"CertificateNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Lands_Code",
                table: "Lands",
                column: "Code",
                unique: true,
                filter: "\"Code\" != ''");

            migrationBuilder.CreateIndex(
                name: "IX_Buildings_CertificateNumber",
                table: "Buildings",
                column: "CertificateNumber",
                unique: true,
                filter: "\"CertificateNumber\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Buildings_Code",
                table: "Buildings",
                column: "Code",
                unique: true,
                filter: "\"Code\" != ''");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_MovableProperties_Code",
                table: "MovableProperties");

            migrationBuilder.DropIndex(
                name: "IX_MovableProperties_RegistrationNumber",
                table: "MovableProperties");

            migrationBuilder.DropIndex(
                name: "IX_MovableProperties_VinCode",
                table: "MovableProperties");

            migrationBuilder.DropIndex(
                name: "IX_LegalPeople_Code",
                table: "LegalPeople");

            migrationBuilder.DropIndex(
                name: "IX_LegalPeople_RegistrationNumber",
                table: "LegalPeople");

            migrationBuilder.DropIndex(
                name: "IX_LegalPeople_TaxNumber",
                table: "LegalPeople");

            migrationBuilder.DropIndex(
                name: "IX_Lands_CertificateNumber",
                table: "Lands");

            migrationBuilder.DropIndex(
                name: "IX_Lands_Code",
                table: "Lands");

            migrationBuilder.DropIndex(
                name: "IX_Buildings_CertificateNumber",
                table: "Buildings");

            migrationBuilder.DropIndex(
                name: "IX_Buildings_Code",
                table: "Buildings");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "MovableProperties");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "LegalPeople");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Lands");

            migrationBuilder.DropColumn(
                name: "Code",
                table: "Buildings");

            migrationBuilder.AlterColumn<string>(
                name: "VinCode",
                table: "MovableProperties",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "RegistrationNumber",
                table: "MovableProperties",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TaxNumber",
                table: "LegalPeople",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "RegistrationNumber",
                table: "LegalPeople",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "RegistrationDate",
                table: "LegalPeople",
                type: "timestamp without time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "timestamp without time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CertificateNumber",
                table: "Lands",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "CertificateNumber",
                table: "Buildings",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
