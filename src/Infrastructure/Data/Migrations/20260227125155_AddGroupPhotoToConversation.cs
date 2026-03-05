using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGroupPhotoToConversation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "GroupPhotoId",
                table: "Conversations",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Conversations_GroupPhotoId",
                table: "Conversations",
                column: "GroupPhotoId");

            migrationBuilder.AddForeignKey(
                name: "FK_Conversations_FileMetadataEntries_GroupPhotoId",
                table: "Conversations",
                column: "GroupPhotoId",
                principalTable: "FileMetadataEntries",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Conversations_FileMetadataEntries_GroupPhotoId",
                table: "Conversations");

            migrationBuilder.DropIndex(
                name: "IX_Conversations_GroupPhotoId",
                table: "Conversations");

            migrationBuilder.DropColumn(
                name: "GroupPhotoId",
                table: "Conversations");
        }
    }
}
