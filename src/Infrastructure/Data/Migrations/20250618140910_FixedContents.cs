using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class FixedContents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CommunityContent_Communities_CommunityId",
                table: "CommunityContent");

            migrationBuilder.DropForeignKey(
                name: "FK_ProvinceContent_Provinces_ProvinceId",
                table: "ProvinceContent");

            migrationBuilder.DropForeignKey(
                name: "FK_RepublicContent_Republics_RepublicId",
                table: "RepublicContent");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RepublicContent",
                table: "RepublicContent");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProvinceContent",
                table: "ProvinceContent");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CommunityContent",
                table: "CommunityContent");

            migrationBuilder.RenameTable(
                name: "RepublicContent",
                newName: "RepublicContents");

            migrationBuilder.RenameTable(
                name: "ProvinceContent",
                newName: "ProvinceContents");

            migrationBuilder.RenameTable(
                name: "CommunityContent",
                newName: "CommunityContents");

            migrationBuilder.RenameIndex(
                name: "IX_RepublicContent_RepublicId",
                table: "RepublicContents",
                newName: "IX_RepublicContents_RepublicId");

            migrationBuilder.RenameIndex(
                name: "IX_ProvinceContent_ProvinceId",
                table: "ProvinceContents",
                newName: "IX_ProvinceContents_ProvinceId");

            migrationBuilder.RenameIndex(
                name: "IX_CommunityContent_CommunityId",
                table: "CommunityContents",
                newName: "IX_CommunityContents_CommunityId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RepublicContents",
                table: "RepublicContents",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProvinceContents",
                table: "ProvinceContents",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CommunityContents",
                table: "CommunityContents",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CommunityContents_Communities_CommunityId",
                table: "CommunityContents",
                column: "CommunityId",
                principalTable: "Communities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProvinceContents_Provinces_ProvinceId",
                table: "ProvinceContents",
                column: "ProvinceId",
                principalTable: "Provinces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RepublicContents_Republics_RepublicId",
                table: "RepublicContents",
                column: "RepublicId",
                principalTable: "Republics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CommunityContents_Communities_CommunityId",
                table: "CommunityContents");

            migrationBuilder.DropForeignKey(
                name: "FK_ProvinceContents_Provinces_ProvinceId",
                table: "ProvinceContents");

            migrationBuilder.DropForeignKey(
                name: "FK_RepublicContents_Republics_RepublicId",
                table: "RepublicContents");

            migrationBuilder.DropPrimaryKey(
                name: "PK_RepublicContents",
                table: "RepublicContents");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProvinceContents",
                table: "ProvinceContents");

            migrationBuilder.DropPrimaryKey(
                name: "PK_CommunityContents",
                table: "CommunityContents");

            migrationBuilder.RenameTable(
                name: "RepublicContents",
                newName: "RepublicContent");

            migrationBuilder.RenameTable(
                name: "ProvinceContents",
                newName: "ProvinceContent");

            migrationBuilder.RenameTable(
                name: "CommunityContents",
                newName: "CommunityContent");

            migrationBuilder.RenameIndex(
                name: "IX_RepublicContents_RepublicId",
                table: "RepublicContent",
                newName: "IX_RepublicContent_RepublicId");

            migrationBuilder.RenameIndex(
                name: "IX_ProvinceContents_ProvinceId",
                table: "ProvinceContent",
                newName: "IX_ProvinceContent_ProvinceId");

            migrationBuilder.RenameIndex(
                name: "IX_CommunityContents_CommunityId",
                table: "CommunityContent",
                newName: "IX_CommunityContent_CommunityId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_RepublicContent",
                table: "RepublicContent",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProvinceContent",
                table: "ProvinceContent",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_CommunityContent",
                table: "CommunityContent",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_CommunityContent_Communities_CommunityId",
                table: "CommunityContent",
                column: "CommunityId",
                principalTable: "Communities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ProvinceContent_Provinces_ProvinceId",
                table: "ProvinceContent",
                column: "ProvinceId",
                principalTable: "Provinces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RepublicContent_Republics_RepublicId",
                table: "RepublicContent",
                column: "RepublicId",
                principalTable: "Republics",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
