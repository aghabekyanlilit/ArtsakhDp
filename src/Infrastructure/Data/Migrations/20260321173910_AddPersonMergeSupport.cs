using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPersonMergeSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_People_People_MergedToPersonId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_SocialCard",
                table: "People");

            migrationBuilder.DropCheckConstraint(
                name: "CK_People_SocialCard_Length",
                table: "People");

            migrationBuilder.AlterColumn<string>(
                name: "RetainedPersonOldSocialCard",
                table: "PersonMergeHistories",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "MergedPersonOldSocialCard",
                table: "PersonMergeHistories",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "SocialCard",
                table: "People",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character(10)",
                oldFixedLength: true,
                oldMaxLength: 10);

            migrationBuilder.AlterColumn<bool>(
                name: "IsPreverified",
                table: "People",
                type: "boolean",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<bool>(
                name: "IsLocalCitizen",
                table: "People",
                type: "boolean",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.CreateIndex(
                name: "IX_People_SocialCard",
                table: "People",
                column: "SocialCard",
                unique: true,
                filter: "\"SocialCard\" IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_People_People_MergedToPersonId",
                table: "People",
                column: "MergedToPersonId",
                principalTable: "People",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_People_People_MergedToPersonId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_SocialCard",
                table: "People");

            migrationBuilder.AlterColumn<string>(
                name: "RetainedPersonOldSocialCard",
                table: "PersonMergeHistories",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "MergedPersonOldSocialCard",
                table: "PersonMergeHistories",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "SocialCard",
                table: "People",
                type: "character(10)",
                fixedLength: true,
                maxLength: 10,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsPreverified",
                table: "People",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsLocalCitizen",
                table: "People",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_People_SocialCard",
                table: "People",
                column: "SocialCard",
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_People_SocialCard_Length",
                table: "People",
                sql: "LENGTH(\"SocialCard\") = 10");

            migrationBuilder.AddForeignKey(
                name: "FK_People_People_MergedToPersonId",
                table: "People",
                column: "MergedToPersonId",
                principalTable: "People",
                principalColumn: "Id");
        }
    }
}
