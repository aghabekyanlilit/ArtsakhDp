using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedHasFilesInAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CertificateDetails",
                table: "Buildings");

            migrationBuilder.AddColumn<bool>(
                name: "HasCertificateFiles",
                table: "MovableProperties",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasTechnicalPassportFiles",
                table: "MovableProperties",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasCertificateFiles",
                table: "LegalPeople",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasRegistryExtractFiles",
                table: "LegalPeople",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "CertificateNumber",
                table: "Lands",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "HasCertificateFiles",
                table: "Lands",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasCertificateFiles",
                table: "Buildings",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HasCertificateFiles",
                table: "MovableProperties");

            migrationBuilder.DropColumn(
                name: "HasTechnicalPassportFiles",
                table: "MovableProperties");

            migrationBuilder.DropColumn(
                name: "HasCertificateFiles",
                table: "LegalPeople");

            migrationBuilder.DropColumn(
                name: "HasRegistryExtractFiles",
                table: "LegalPeople");

            migrationBuilder.DropColumn(
                name: "CertificateNumber",
                table: "Lands");

            migrationBuilder.DropColumn(
                name: "HasCertificateFiles",
                table: "Lands");

            migrationBuilder.DropColumn(
                name: "HasCertificateFiles",
                table: "Buildings");

            migrationBuilder.AddColumn<string>(
                name: "CertificateDetails",
                table: "Buildings",
                type: "text",
                nullable: false,
                defaultValue: "");
        }
    }
}
