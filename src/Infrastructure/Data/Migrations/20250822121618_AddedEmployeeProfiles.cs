using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedEmployeeProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeePermissions_AspNetUsers_UserId",
                table: "EmployeePermissions");

            migrationBuilder.DropIndex(
                name: "IX_EmployeePermissions_UserId",
                table: "EmployeePermissions");

            migrationBuilder.DropColumn(
                name: "UserId",
                table: "EmployeePermissions");

            migrationBuilder.RenameColumn(
                name: "Middlename",
                table: "PersonTranslations",
                newName: "MiddleName");

            migrationBuilder.RenameColumn(
                name: "Lastname",
                table: "PersonTranslations",
                newName: "LastName");

            migrationBuilder.RenameColumn(
                name: "Firstname",
                table: "PersonTranslations",
                newName: "FirstName");

            migrationBuilder.AlterColumn<string>(
                name: "MiddleName",
                table: "PersonTranslations",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40);

            migrationBuilder.AlterColumn<string>(
                name: "LastName",
                table: "PersonTranslations",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40);

            migrationBuilder.AlterColumn<string>(
                name: "FirstName",
                table: "PersonTranslations",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(40)",
                oldMaxLength: 40);

            migrationBuilder.AddColumn<Guid>(
                name: "EmployeeProfileId",
                table: "EmployeePermissions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "EmployeeProfiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FirstName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    MiddleName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    LastName = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    UserId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeProfiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployeeProfiles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePermissions_EmployeeProfileId",
                table: "EmployeePermissions",
                column: "EmployeeProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeProfiles_UserId",
                table: "EmployeeProfiles",
                column: "UserId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeePermissions_EmployeeProfiles_EmployeeProfileId",
                table: "EmployeePermissions",
                column: "EmployeeProfileId",
                principalTable: "EmployeeProfiles",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EmployeePermissions_EmployeeProfiles_EmployeeProfileId",
                table: "EmployeePermissions");

            migrationBuilder.DropTable(
                name: "EmployeeProfiles");

            migrationBuilder.DropIndex(
                name: "IX_EmployeePermissions_EmployeeProfileId",
                table: "EmployeePermissions");

            migrationBuilder.DropColumn(
                name: "EmployeeProfileId",
                table: "EmployeePermissions");

            migrationBuilder.RenameColumn(
                name: "MiddleName",
                table: "PersonTranslations",
                newName: "Middlename");

            migrationBuilder.RenameColumn(
                name: "LastName",
                table: "PersonTranslations",
                newName: "Lastname");

            migrationBuilder.RenameColumn(
                name: "FirstName",
                table: "PersonTranslations",
                newName: "Firstname");

            migrationBuilder.AlterColumn<string>(
                name: "Middlename",
                table: "PersonTranslations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "Lastname",
                table: "PersonTranslations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AlterColumn<string>(
                name: "Firstname",
                table: "PersonTranslations",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AddColumn<string>(
                name: "UserId",
                table: "EmployeePermissions",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeePermissions_UserId",
                table: "EmployeePermissions",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_EmployeePermissions_AspNetUsers_UserId",
                table: "EmployeePermissions",
                column: "UserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
