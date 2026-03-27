using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedNewsVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NewsAdditionalImages_NewsItems_NewsItemId",
                table: "NewsAdditionalImages");

            migrationBuilder.DropForeignKey(
                name: "FK_NewsItems_FileMetadataEntries_MainImageId",
                table: "NewsItems");

            migrationBuilder.DropForeignKey(
                name: "FK_NewsPdfs_NewsItems_NewsItemId",
                table: "NewsPdfs");

            migrationBuilder.DropForeignKey(
                name: "FK_NewsTranslations_NewsItems_NewsItemId",
                table: "NewsTranslations");

            migrationBuilder.DropColumn(
                name: "PublishDate",
                table: "NewsItems");

            migrationBuilder.DropColumn(
                name: "State",
                table: "NewsItems");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "NewsItems");

            migrationBuilder.RenameColumn(
                name: "NewsItemId",
                table: "NewsTranslations",
                newName: "NewsVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_NewsTranslations_NewsItemId",
                table: "NewsTranslations",
                newName: "IX_NewsTranslations_NewsVersionId");

            migrationBuilder.RenameColumn(
                name: "NewsItemId",
                table: "NewsPdfs",
                newName: "NewsVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_NewsPdfs_NewsItemId",
                table: "NewsPdfs",
                newName: "IX_NewsPdfs_NewsVersionId");

            migrationBuilder.RenameColumn(
                name: "MainImageId",
                table: "NewsItems",
                newName: "CurrentPublishedVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_NewsItems_MainImageId",
                table: "NewsItems",
                newName: "IX_NewsItems_CurrentPublishedVersionId");

            migrationBuilder.RenameColumn(
                name: "NewsItemId",
                table: "NewsAdditionalImages",
                newName: "NewsVersionId");

            migrationBuilder.RenameIndex(
                name: "IX_NewsAdditionalImages_NewsItemId",
                table: "NewsAdditionalImages",
                newName: "IX_NewsAdditionalImages_NewsVersionId");

            migrationBuilder.CreateTable(
                name: "NewsVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NewsItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    PublishDate = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    State = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    MainImageId = table.Column<Guid>(type: "uuid", nullable: true),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NewsVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NewsVersions_FileMetadataEntries_MainImageId",
                        column: x => x.MainImageId,
                        principalTable: "FileMetadataEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_NewsVersions_NewsItems_NewsItemId",
                        column: x => x.NewsItemId,
                        principalTable: "NewsItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NewsVersions_MainImageId",
                table: "NewsVersions",
                column: "MainImageId");

            migrationBuilder.CreateIndex(
                name: "IX_NewsVersions_NewsItemId",
                table: "NewsVersions",
                column: "NewsItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_NewsAdditionalImages_NewsVersions_NewsVersionId",
                table: "NewsAdditionalImages",
                column: "NewsVersionId",
                principalTable: "NewsVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_NewsItems_NewsVersions_CurrentPublishedVersionId",
                table: "NewsItems",
                column: "CurrentPublishedVersionId",
                principalTable: "NewsVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_NewsPdfs_NewsVersions_NewsVersionId",
                table: "NewsPdfs",
                column: "NewsVersionId",
                principalTable: "NewsVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_NewsTranslations_NewsVersions_NewsVersionId",
                table: "NewsTranslations",
                column: "NewsVersionId",
                principalTable: "NewsVersions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NewsAdditionalImages_NewsVersions_NewsVersionId",
                table: "NewsAdditionalImages");

            migrationBuilder.DropForeignKey(
                name: "FK_NewsItems_NewsVersions_CurrentPublishedVersionId",
                table: "NewsItems");

            migrationBuilder.DropForeignKey(
                name: "FK_NewsPdfs_NewsVersions_NewsVersionId",
                table: "NewsPdfs");

            migrationBuilder.DropForeignKey(
                name: "FK_NewsTranslations_NewsVersions_NewsVersionId",
                table: "NewsTranslations");

            migrationBuilder.DropTable(
                name: "NewsVersions");

            migrationBuilder.RenameColumn(
                name: "NewsVersionId",
                table: "NewsTranslations",
                newName: "NewsItemId");

            migrationBuilder.RenameIndex(
                name: "IX_NewsTranslations_NewsVersionId",
                table: "NewsTranslations",
                newName: "IX_NewsTranslations_NewsItemId");

            migrationBuilder.RenameColumn(
                name: "NewsVersionId",
                table: "NewsPdfs",
                newName: "NewsItemId");

            migrationBuilder.RenameIndex(
                name: "IX_NewsPdfs_NewsVersionId",
                table: "NewsPdfs",
                newName: "IX_NewsPdfs_NewsItemId");

            migrationBuilder.RenameColumn(
                name: "CurrentPublishedVersionId",
                table: "NewsItems",
                newName: "MainImageId");

            migrationBuilder.RenameIndex(
                name: "IX_NewsItems_CurrentPublishedVersionId",
                table: "NewsItems",
                newName: "IX_NewsItems_MainImageId");

            migrationBuilder.RenameColumn(
                name: "NewsVersionId",
                table: "NewsAdditionalImages",
                newName: "NewsItemId");

            migrationBuilder.RenameIndex(
                name: "IX_NewsAdditionalImages_NewsVersionId",
                table: "NewsAdditionalImages",
                newName: "IX_NewsAdditionalImages_NewsItemId");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "PublishDate",
                table: "NewsItems",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<int>(
                name: "State",
                table: "NewsItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Status",
                table: "NewsItems",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddForeignKey(
                name: "FK_NewsAdditionalImages_NewsItems_NewsItemId",
                table: "NewsAdditionalImages",
                column: "NewsItemId",
                principalTable: "NewsItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_NewsItems_FileMetadataEntries_MainImageId",
                table: "NewsItems",
                column: "MainImageId",
                principalTable: "FileMetadataEntries",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_NewsPdfs_NewsItems_NewsItemId",
                table: "NewsPdfs",
                column: "NewsItemId",
                principalTable: "NewsItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_NewsTranslations_NewsItems_NewsItemId",
                table: "NewsTranslations",
                column: "NewsItemId",
                principalTable: "NewsItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
