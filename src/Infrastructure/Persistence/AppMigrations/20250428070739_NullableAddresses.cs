using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Persistence.AppMigrations
{
    /// <inheritdoc />
    public partial class NullableAddresses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_People_Addresses_BirthplaceId",
                table: "People");

            migrationBuilder.DropForeignKey(
                name: "FK_People_Addresses_RegistrationAddressId",
                table: "People");

            migrationBuilder.DropForeignKey(
                name: "FK_People_Addresses_ResidentialAddressId",
                table: "People");

            migrationBuilder.AlterColumn<Guid>(
                name: "ResidentialAddressId",
                table: "People",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "RegistrationAddressId",
                table: "People",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<Guid>(
                name: "BirthplaceId",
                table: "People",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddForeignKey(
                name: "FK_People_Addresses_BirthplaceId",
                table: "People",
                column: "BirthplaceId",
                principalTable: "Addresses",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_People_Addresses_RegistrationAddressId",
                table: "People",
                column: "RegistrationAddressId",
                principalTable: "Addresses",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_People_Addresses_ResidentialAddressId",
                table: "People",
                column: "ResidentialAddressId",
                principalTable: "Addresses",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_People_Addresses_BirthplaceId",
                table: "People");

            migrationBuilder.DropForeignKey(
                name: "FK_People_Addresses_RegistrationAddressId",
                table: "People");

            migrationBuilder.DropForeignKey(
                name: "FK_People_Addresses_ResidentialAddressId",
                table: "People");

            migrationBuilder.AlterColumn<Guid>(
                name: "ResidentialAddressId",
                table: "People",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "RegistrationAddressId",
                table: "People",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "BirthplaceId",
                table: "People",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_People_Addresses_BirthplaceId",
                table: "People",
                column: "BirthplaceId",
                principalTable: "Addresses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_People_Addresses_RegistrationAddressId",
                table: "People",
                column: "RegistrationAddressId",
                principalTable: "Addresses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_People_Addresses_ResidentialAddressId",
                table: "People",
                column: "ResidentialAddressId",
                principalTable: "Addresses",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
