using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Persistence.AppMigrations
{
    /// <inheritdoc />
    public partial class AddedAddresses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AddressNotMatch",
                table: "People",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "BirthplaceBrief",
                table: "People",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BirthplaceId",
                table: "People",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "RegistrationAddressId",
                table: "People",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "RegistrationBrief",
                table: "People",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ResidentialAddressId",
                table: "People",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "ResidentialBrief",
                table: "People",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PersonRelationships",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FromPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    RelationshipType = table.Column<int>(type: "integer", nullable: false),
                    Language = table.Column<int>(type: "integer", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonRelationships", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonRelationships_People_FromPersonId",
                        column: x => x.FromPersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PersonRelationships_People_ToPersonId",
                        column: x => x.ToPersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Republics",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: true),
                    RepublicType = table.Column<int>(type: "integer", nullable: false),
                    DisableTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Republics", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Provinces",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: true),
                    RepublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    DisableTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Provinces", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Provinces_Republics_RepublicId",
                        column: x => x.RepublicId,
                        principalTable: "Republics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Communities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: true),
                    ProvinceId = table.Column<Guid>(type: "uuid", nullable: false),
                    CommunityType = table.Column<int>(type: "integer", nullable: false),
                    DisableTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Communities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Communities_Provinces_ProvinceId",
                        column: x => x.ProvinceId,
                        principalTable: "Provinces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Addresses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RepublicId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProvinceId = table.Column<Guid>(type: "uuid", nullable: true),
                    CommunityId = table.Column<Guid>(type: "uuid", nullable: true),
                    StreetAndNumber = table.Column<string>(type: "text", nullable: true),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Addresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Addresses_Communities_CommunityId",
                        column: x => x.CommunityId,
                        principalTable: "Communities",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Addresses_Provinces_ProvinceId",
                        column: x => x.ProvinceId,
                        principalTable: "Provinces",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Addresses_Republics_RepublicId",
                        column: x => x.RepublicId,
                        principalTable: "Republics",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_People_BirthplaceId",
                table: "People",
                column: "BirthplaceId");

            migrationBuilder.CreateIndex(
                name: "IX_People_RegistrationAddressId",
                table: "People",
                column: "RegistrationAddressId");

            migrationBuilder.CreateIndex(
                name: "IX_People_ResidentialAddressId",
                table: "People",
                column: "ResidentialAddressId");

            migrationBuilder.CreateIndex(
                name: "IX_Addresses_CommunityId",
                table: "Addresses",
                column: "CommunityId");

            migrationBuilder.CreateIndex(
                name: "IX_Addresses_ProvinceId",
                table: "Addresses",
                column: "ProvinceId");

            migrationBuilder.CreateIndex(
                name: "IX_Addresses_RepublicId",
                table: "Addresses",
                column: "RepublicId");

            migrationBuilder.CreateIndex(
                name: "IX_Communities_ProvinceId",
                table: "Communities",
                column: "ProvinceId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonRelationships_FromPersonId",
                table: "PersonRelationships",
                column: "FromPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonRelationships_ToPersonId",
                table: "PersonRelationships",
                column: "ToPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_Provinces_RepublicId",
                table: "Provinces",
                column: "RepublicId");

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

            migrationBuilder.DropTable(
                name: "Addresses");

            migrationBuilder.DropTable(
                name: "PersonRelationships");

            migrationBuilder.DropTable(
                name: "Communities");

            migrationBuilder.DropTable(
                name: "Provinces");

            migrationBuilder.DropTable(
                name: "Republics");

            migrationBuilder.DropIndex(
                name: "IX_People_BirthplaceId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_RegistrationAddressId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_ResidentialAddressId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "AddressNotMatch",
                table: "People");

            migrationBuilder.DropColumn(
                name: "BirthplaceBrief",
                table: "People");

            migrationBuilder.DropColumn(
                name: "BirthplaceId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "RegistrationAddressId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "RegistrationBrief",
                table: "People");

            migrationBuilder.DropColumn(
                name: "ResidentialAddressId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "ResidentialBrief",
                table: "People");
        }
    }
}
