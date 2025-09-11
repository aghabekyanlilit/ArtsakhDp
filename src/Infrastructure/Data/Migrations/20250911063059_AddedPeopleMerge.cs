using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedPeopleMerge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "MergedToPersonId",
                table: "People",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PersonMergeHistories",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MergedPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    RetainedPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    MergedAt = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    MergedByUserId = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonMergeHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonMergeHistories_People_MergedPersonId",
                        column: x => x.MergedPersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PersonMergeHistories_People_RetainedPersonId",
                        column: x => x.RetainedPersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_People_MergedToPersonId",
                table: "People",
                column: "MergedToPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonMergeHistories_MergedPersonId",
                table: "PersonMergeHistories",
                column: "MergedPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonMergeHistories_RetainedPersonId",
                table: "PersonMergeHistories",
                column: "RetainedPersonId");

            migrationBuilder.AddForeignKey(
                name: "FK_People_People_MergedToPersonId",
                table: "People",
                column: "MergedToPersonId",
                principalTable: "People",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_People_People_MergedToPersonId",
                table: "People");

            migrationBuilder.DropTable(
                name: "PersonMergeHistories");

            migrationBuilder.DropIndex(
                name: "IX_People_MergedToPersonId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "MergedToPersonId",
                table: "People");
        }
    }
}
