using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedOldSocialCards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MergedPersonOldSocialCard",
                table: "PersonMergeHistories",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "RetainedPersonOldSocialCard",
                table: "PersonMergeHistories",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MergedPersonOldSocialCard",
                table: "PersonMergeHistories");

            migrationBuilder.DropColumn(
                name: "RetainedPersonOldSocialCard",
                table: "PersonMergeHistories");
        }
    }
}
