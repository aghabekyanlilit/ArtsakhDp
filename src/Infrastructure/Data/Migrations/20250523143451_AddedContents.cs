using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedContents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Republics_Name",
                table: "Republics");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Republics");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Provinces");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "Communities");

            migrationBuilder.CreateTable(
                name: "CommunityContent",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Language = table.Column<int>(type: "integer", nullable: false),
                    CommunityId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityContent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunityContent_Communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "Communities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProvinceContent",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Language = table.Column<int>(type: "integer", nullable: false),
                    ProvinceId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProvinceContent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProvinceContent_Provinces_ProvinceId",
                        column: x => x.ProvinceId,
                        principalTable: "Provinces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RepublicContent",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Language = table.Column<int>(type: "integer", nullable: false),
                    RepublicId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RepublicContent", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RepublicContent_Republics_RepublicId",
                        column: x => x.RepublicId,
                        principalTable: "Republics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityContent_CommunityId",
                table: "CommunityContent",
                column: "CommunityId");

            migrationBuilder.CreateIndex(
                name: "IX_ProvinceContent_ProvinceId",
                table: "ProvinceContent",
                column: "ProvinceId");

            migrationBuilder.CreateIndex(
                name: "IX_RepublicContent_RepublicId",
                table: "RepublicContent",
                column: "RepublicId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommunityContent");

            migrationBuilder.DropTable(
                name: "ProvinceContent");

            migrationBuilder.DropTable(
                name: "RepublicContent");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Republics",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Provinces",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "Communities",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_Republics_Name",
                table: "Republics",
                column: "Name",
                unique: true);
        }
    }
}
