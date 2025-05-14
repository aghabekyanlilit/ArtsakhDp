using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemovedBriefsFromAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Communities_Provinces_ProvinceId",
                table: "Communities");

            migrationBuilder.DropForeignKey(
                name: "FK_Provinces_Republics_RepublicId",
                table: "Provinces");

            migrationBuilder.DropColumn(
                name: "AddressBrief",
                table: "LegalPeople");

            migrationBuilder.DropColumn(
                name: "AddressBrief",
                table: "Lands");

            migrationBuilder.DropColumn(
                name: "RegistrationBrief",
                table: "Buildings");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Republics",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Provinces",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "SocialCard",
                table: "People",
                type: "character(10)",
                fixedLength: true,
                maxLength: 10,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "People",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Communities",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.CreateIndex(
                name: "IX_Republics_Name",
                table: "Republics",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_People_SocialCard",
                table: "People",
                column: "SocialCard",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Communities_Provinces_ProvinceId",
                table: "Communities",
                column: "ProvinceId",
                principalTable: "Provinces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Provinces_Republics_RepublicId",
                table: "Provinces",
                column: "RepublicId",
                principalTable: "Republics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Communities_Provinces_ProvinceId",
                table: "Communities");

            migrationBuilder.DropForeignKey(
                name: "FK_Provinces_Republics_RepublicId",
                table: "Provinces");

            migrationBuilder.DropIndex(
                name: "IX_Republics_Name",
                table: "Republics");

            migrationBuilder.DropIndex(
                name: "IX_People_SocialCard",
                table: "People");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Republics",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Provinces",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "SocialCard",
                table: "People",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character(10)",
                oldFixedLength: true,
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<string>(
                name: "PhoneNumber",
                table: "People",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<string>(
                name: "AddressBrief",
                table: "LegalPeople",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AddressBrief",
                table: "Lands",
                type: "text",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Communities",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AddColumn<string>(
                name: "RegistrationBrief",
                table: "Buildings",
                type: "text",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Communities_Provinces_ProvinceId",
                table: "Communities",
                column: "ProvinceId",
                principalTable: "Provinces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Provinces_Republics_RepublicId",
                table: "Provinces",
                column: "RepublicId",
                principalTable: "Republics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
