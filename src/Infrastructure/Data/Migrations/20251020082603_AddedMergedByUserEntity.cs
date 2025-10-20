using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedMergedByUserEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PersonMergeHistories_People_MergedPersonId",
                table: "PersonMergeHistories");

            migrationBuilder.DropForeignKey(
                name: "FK_PersonMergeHistories_People_RetainedPersonId",
                table: "PersonMergeHistories");

            migrationBuilder.CreateIndex(
                name: "IX_PersonMergeHistories_MergedByUserId",
                table: "PersonMergeHistories",
                column: "MergedByUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_PersonMergeHistories_AspNetUsers_MergedByUserId",
                table: "PersonMergeHistories",
                column: "MergedByUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PersonMergeHistories_People_MergedPersonId",
                table: "PersonMergeHistories",
                column: "MergedPersonId",
                principalTable: "People",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PersonMergeHistories_People_RetainedPersonId",
                table: "PersonMergeHistories",
                column: "RetainedPersonId",
                principalTable: "People",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PersonMergeHistories_AspNetUsers_MergedByUserId",
                table: "PersonMergeHistories");

            migrationBuilder.DropForeignKey(
                name: "FK_PersonMergeHistories_People_MergedPersonId",
                table: "PersonMergeHistories");

            migrationBuilder.DropForeignKey(
                name: "FK_PersonMergeHistories_People_RetainedPersonId",
                table: "PersonMergeHistories");

            migrationBuilder.DropIndex(
                name: "IX_PersonMergeHistories_MergedByUserId",
                table: "PersonMergeHistories");

            migrationBuilder.AddForeignKey(
                name: "FK_PersonMergeHistories_People_MergedPersonId",
                table: "PersonMergeHistories",
                column: "MergedPersonId",
                principalTable: "People",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PersonMergeHistories_People_RetainedPersonId",
                table: "PersonMergeHistories",
                column: "RetainedPersonId",
                principalTable: "People",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
