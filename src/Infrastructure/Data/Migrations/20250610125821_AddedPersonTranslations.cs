using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedPersonTranslations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Firstname",
                table: "People");

            migrationBuilder.DropColumn(
                name: "Lastname",
                table: "People");

            migrationBuilder.DropColumn(
                name: "Middlename",
                table: "People");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:hstore", ",,");

            migrationBuilder.CreateTable(
                name: "PersonTranslations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Language = table.Column<string>(type: "text", nullable: false),
                    Firstname = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Middlename = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    Lastname = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonTranslations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonTranslations_People_PersonId",
                        column: x => x.PersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PersonTranslations_PersonId_Language",
                table: "PersonTranslations",
                columns: new[] { "PersonId", "Language" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PersonTranslations");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:hstore", ",,");

            migrationBuilder.AddColumn<Dictionary<string, string>>(
                name: "Firstname",
                table: "People",
                type: "hstore",
                maxLength: 40,
                nullable: false);

            migrationBuilder.AddColumn<Dictionary<string, string>>(
                name: "Lastname",
                table: "People",
                type: "hstore",
                maxLength: 40,
                nullable: false);

            migrationBuilder.AddColumn<Dictionary<string, string>>(
                name: "Middlename",
                table: "People",
                type: "hstore",
                maxLength: 40,
                nullable: false);
        }
    }
}
