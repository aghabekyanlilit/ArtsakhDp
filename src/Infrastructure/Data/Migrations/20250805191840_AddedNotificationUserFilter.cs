using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedNotificationUserFilter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "NotificationUserFilterId",
                table: "Notifications",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NotificationUserFilter",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BirthdateStart = table.Column<string>(type: "text", nullable: true),
                    BirthdateEnd = table.Column<string>(type: "text", nullable: true),
                    Gender = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: true),
                    RegistrationAddressRepublicId = table.Column<Guid>(type: "uuid", nullable: true),
                    RegistrationAddressProvinceId = table.Column<Guid>(type: "uuid", nullable: true),
                    RegistrationAddressCommunityId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResidentialAddressRepublicId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResidentialAddressProvinceId = table.Column<Guid>(type: "uuid", nullable: true),
                    ResidentialAddressCommunityId = table.Column<Guid>(type: "uuid", nullable: true),
                    BirthplaceRepublicId = table.Column<Guid>(type: "uuid", nullable: true),
                    BirthplaceProvinceId = table.Column<Guid>(type: "uuid", nullable: true),
                    BirthplaceCommunityId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationUserFilter", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Notifications_NotificationUserFilterId",
                table: "Notifications",
                column: "NotificationUserFilterId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_NotificationUserFilter_NotificationUserFilter~",
                table: "Notifications",
                column: "NotificationUserFilterId",
                principalTable: "NotificationUserFilter",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Notifications_NotificationUserFilter_NotificationUserFilter~",
                table: "Notifications");

            migrationBuilder.DropTable(
                name: "NotificationUserFilter");

            migrationBuilder.DropIndex(
                name: "IX_Notifications_NotificationUserFilterId",
                table: "Notifications");

            migrationBuilder.DropColumn(
                name: "NotificationUserFilterId",
                table: "Notifications");
        }
    }
}
