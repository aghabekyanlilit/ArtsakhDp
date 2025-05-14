using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddedAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BuildingFileBases");

            migrationBuilder.DropTable(
                name: "PersonFileBases");

            migrationBuilder.DropTable(
                name: "FileBases");

            migrationBuilder.AddColumn<Guid>(
                name: "LandId",
                table: "People",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "LegalPersonId",
                table: "People",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MovablePropertyId",
                table: "People",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FileMetadataEntries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Filename = table.Column<string>(type: "text", nullable: false),
                    Path = table.Column<string>(type: "text", nullable: false),
                    ContentType = table.Column<string>(type: "text", nullable: false),
                    Extenstion = table.Column<string>(type: "text", nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileMetadataEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Lands",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LandType = table.Column<int>(type: "integer", nullable: false),
                    AddressId = table.Column<Guid>(type: "uuid", nullable: false),
                    AddressBrief = table.Column<string>(type: "text", nullable: true),
                    Area = table.Column<decimal>(type: "numeric", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lands", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Lands_Addresses_AddressId",
                        column: x => x.AddressId,
                        principalTable: "Addresses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Lands_People_PersonId",
                        column: x => x.PersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LegalPeople",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    TaxNumber = table.Column<string>(type: "text", nullable: false),
                    OrganizationType = table.Column<int>(type: "integer", nullable: false),
                    RegistrationNumber = table.Column<string>(type: "text", nullable: false),
                    RegistrationDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AddressId = table.Column<Guid>(type: "uuid", nullable: false),
                    AddressBrief = table.Column<string>(type: "text", nullable: true),
                    OwnershipPercentage = table.Column<decimal>(type: "numeric", nullable: false),
                    LastYearTurnover = table.Column<decimal>(type: "numeric", nullable: true),
                    AssetsValue = table.Column<decimal>(type: "numeric", nullable: true),
                    BusinessEstimatedValue = table.Column<decimal>(type: "numeric", nullable: true),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegalPeople", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegalPeople_Addresses_AddressId",
                        column: x => x.AddressId,
                        principalTable: "Addresses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LegalPeople_People_PersonId",
                        column: x => x.PersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MovableProperties",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Brand = table.Column<string>(type: "text", nullable: false),
                    BodyType = table.Column<string>(type: "text", nullable: false),
                    ReleaseDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    VinCode = table.Column<string>(type: "text", nullable: false),
                    RegistrationNumber = table.Column<string>(type: "text", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovableProperties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovableProperties_People_PersonId",
                        column: x => x.PersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BuildingFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BuildingId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileMetadataId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BuildingFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BuildingFiles_Buildings_BuildingId",
                        column: x => x.BuildingId,
                        principalTable: "Buildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BuildingFiles_FileMetadataEntries_FileMetadataId",
                        column: x => x.FileMetadataId,
                        principalTable: "FileMetadataEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PersonFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileMetadataId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileType = table.Column<int>(type: "integer", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonFiles_FileMetadataEntries_FileMetadataId",
                        column: x => x.FileMetadataId,
                        principalTable: "FileMetadataEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PersonFiles_People_PersonId",
                        column: x => x.PersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LandFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LandId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileMetadataId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LandFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LandFiles_FileMetadataEntries_FileMetadataId",
                        column: x => x.FileMetadataId,
                        principalTable: "FileMetadataEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LandFiles_Lands_LandId",
                        column: x => x.LandId,
                        principalTable: "Lands",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LegalPersonFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LegalPersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileMetadataId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileType = table.Column<int>(type: "integer", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LegalPersonFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LegalPersonFiles_FileMetadataEntries_FileMetadataId",
                        column: x => x.FileMetadataId,
                        principalTable: "FileMetadataEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LegalPersonFiles_LegalPeople_LegalPersonId",
                        column: x => x.LegalPersonId,
                        principalTable: "LegalPeople",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "MovablePropertyFiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MovablePropertyId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileMetadataId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileType = table.Column<int>(type: "integer", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MovablePropertyFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MovablePropertyFiles_FileMetadataEntries_FileMetadataId",
                        column: x => x.FileMetadataId,
                        principalTable: "FileMetadataEntries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_MovablePropertyFiles_MovableProperties_MovablePropertyId",
                        column: x => x.MovablePropertyId,
                        principalTable: "MovableProperties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_People_LandId",
                table: "People",
                column: "LandId");

            migrationBuilder.CreateIndex(
                name: "IX_People_LegalPersonId",
                table: "People",
                column: "LegalPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_People_MovablePropertyId",
                table: "People",
                column: "MovablePropertyId");

            migrationBuilder.CreateIndex(
                name: "IX_BuildingFiles_BuildingId",
                table: "BuildingFiles",
                column: "BuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_BuildingFiles_FileMetadataId",
                table: "BuildingFiles",
                column: "FileMetadataId");

            migrationBuilder.CreateIndex(
                name: "IX_LandFiles_FileMetadataId",
                table: "LandFiles",
                column: "FileMetadataId");

            migrationBuilder.CreateIndex(
                name: "IX_LandFiles_LandId",
                table: "LandFiles",
                column: "LandId");

            migrationBuilder.CreateIndex(
                name: "IX_Lands_AddressId",
                table: "Lands",
                column: "AddressId");

            migrationBuilder.CreateIndex(
                name: "IX_Lands_PersonId",
                table: "Lands",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_LegalPeople_AddressId",
                table: "LegalPeople",
                column: "AddressId");

            migrationBuilder.CreateIndex(
                name: "IX_LegalPeople_PersonId",
                table: "LegalPeople",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_LegalPersonFiles_FileMetadataId",
                table: "LegalPersonFiles",
                column: "FileMetadataId");

            migrationBuilder.CreateIndex(
                name: "IX_LegalPersonFiles_LegalPersonId",
                table: "LegalPersonFiles",
                column: "LegalPersonId");

            migrationBuilder.CreateIndex(
                name: "IX_MovableProperties_PersonId",
                table: "MovableProperties",
                column: "PersonId");

            migrationBuilder.CreateIndex(
                name: "IX_MovablePropertyFiles_FileMetadataId",
                table: "MovablePropertyFiles",
                column: "FileMetadataId");

            migrationBuilder.CreateIndex(
                name: "IX_MovablePropertyFiles_MovablePropertyId",
                table: "MovablePropertyFiles",
                column: "MovablePropertyId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonFiles_FileMetadataId",
                table: "PersonFiles",
                column: "FileMetadataId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonFiles_PersonId",
                table: "PersonFiles",
                column: "PersonId");

            migrationBuilder.AddForeignKey(
                name: "FK_People_Lands_LandId",
                table: "People",
                column: "LandId",
                principalTable: "Lands",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_People_LegalPeople_LegalPersonId",
                table: "People",
                column: "LegalPersonId",
                principalTable: "LegalPeople",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_People_MovableProperties_MovablePropertyId",
                table: "People",
                column: "MovablePropertyId",
                principalTable: "MovableProperties",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_People_Lands_LandId",
                table: "People");

            migrationBuilder.DropForeignKey(
                name: "FK_People_LegalPeople_LegalPersonId",
                table: "People");

            migrationBuilder.DropForeignKey(
                name: "FK_People_MovableProperties_MovablePropertyId",
                table: "People");

            migrationBuilder.DropTable(
                name: "BuildingFiles");

            migrationBuilder.DropTable(
                name: "LandFiles");

            migrationBuilder.DropTable(
                name: "LegalPersonFiles");

            migrationBuilder.DropTable(
                name: "MovablePropertyFiles");

            migrationBuilder.DropTable(
                name: "PersonFiles");

            migrationBuilder.DropTable(
                name: "Lands");

            migrationBuilder.DropTable(
                name: "LegalPeople");

            migrationBuilder.DropTable(
                name: "MovableProperties");

            migrationBuilder.DropTable(
                name: "FileMetadataEntries");

            migrationBuilder.DropIndex(
                name: "IX_People_LandId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_LegalPersonId",
                table: "People");

            migrationBuilder.DropIndex(
                name: "IX_People_MovablePropertyId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "LandId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "LegalPersonId",
                table: "People");

            migrationBuilder.DropColumn(
                name: "MovablePropertyId",
                table: "People");

            migrationBuilder.CreateTable(
                name: "FileBases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ContentType = table.Column<string>(type: "text", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    Extenstion = table.Column<string>(type: "text", nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    FileType = table.Column<int>(type: "integer", nullable: false),
                    Filename = table.Column<string>(type: "text", nullable: false),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true),
                    Path = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FileBases", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BuildingFileBases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BuildingId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileBaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BuildingFileBases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BuildingFileBases_Buildings_BuildingId",
                        column: x => x.BuildingId,
                        principalTable: "Buildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BuildingFileBases_FileBases_FileBaseId",
                        column: x => x.FileBaseId,
                        principalTable: "FileBases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PersonFileBases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FileBaseId = table.Column<Guid>(type: "uuid", nullable: false),
                    PersonId = table.Column<Guid>(type: "uuid", nullable: false),
                    Created = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<string>(type: "text", nullable: true),
                    LastModified = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastModifiedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PersonFileBases", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PersonFileBases_FileBases_FileBaseId",
                        column: x => x.FileBaseId,
                        principalTable: "FileBases",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PersonFileBases_People_PersonId",
                        column: x => x.PersonId,
                        principalTable: "People",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BuildingFileBases_BuildingId",
                table: "BuildingFileBases",
                column: "BuildingId");

            migrationBuilder.CreateIndex(
                name: "IX_BuildingFileBases_FileBaseId",
                table: "BuildingFileBases",
                column: "FileBaseId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonFileBases_FileBaseId",
                table: "PersonFileBases",
                column: "FileBaseId");

            migrationBuilder.CreateIndex(
                name: "IX_PersonFileBases_PersonId",
                table: "PersonFileBases",
                column: "PersonId");
        }
    }
}
