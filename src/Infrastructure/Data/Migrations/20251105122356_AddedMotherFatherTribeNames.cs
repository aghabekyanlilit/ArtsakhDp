using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedMotherFatherTribeNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TribeName",
                table: "People",
                newName: "MotherTribeName");

            migrationBuilder.AddColumn<string>(
                name: "FatherTribeName",
                table: "People",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FatherTribeName",
                table: "People");

            migrationBuilder.RenameColumn(
                name: "MotherTribeName",
                table: "People",
                newName: "TribeName");
        }
    }
}
