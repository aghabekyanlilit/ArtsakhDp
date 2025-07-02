using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedContentsIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_RepublicContents_RepublicId_Language",
                table: "RepublicContents",
                columns: new[] { "RepublicId", "Language" });

            migrationBuilder.CreateIndex(
                name: "IX_ProvinceContents_ProvinceId_Language",
                table: "ProvinceContents",
                columns: new[] { "ProvinceId", "Language" });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityContents_CommunityId_Language",
                table: "CommunityContents",
                columns: new[] { "CommunityId", "Language" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RepublicContents_RepublicId_Language",
                table: "RepublicContents");

            migrationBuilder.DropIndex(
                name: "IX_ProvinceContents_ProvinceId_Language",
                table: "ProvinceContents");

            migrationBuilder.DropIndex(
                name: "IX_CommunityContents_CommunityId_Language",
                table: "CommunityContents");
        }
    }
}
