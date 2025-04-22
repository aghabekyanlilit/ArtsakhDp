using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtsakhApp.Infrastructure.Persistence.AppMigrations
{
    /// <inheritdoc />
    public partial class AddedPeople : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:hstore", ",,");

            migrationBuilder.CreateTable(
                name: "People",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Firstname = table.Column<Dictionary<string, string>>(type: "hstore", nullable: true),
                    Lastname = table.Column<Dictionary<string, string>>(type: "hstore", nullable: true),
                    Middlename = table.Column<Dictionary<string, string>>(type: "hstore", nullable: true),
                    SocialCard = table.Column<string>(type: "text", nullable: true),
                    Birthdate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    Email = table.Column<string>(type: "text", nullable: true),
                    IdentifierNumber = table.Column<string>(type: "text", nullable: true),
                    IdentityDocumentType = table.Column<int>(type: "integer", nullable: false),
                    IdentityDocumentNumber = table.Column<string>(type: "text", nullable: true),
                    DocumentIssueDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DocumentExpiryDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DocumentIssuer = table.Column<string>(type: "text", nullable: true),
                    Gender = table.Column<int>(type: "integer", nullable: false),
                    Education = table.Column<string>(type: "text", nullable: true),
                    Degree = table.Column<string>(type: "text", nullable: true),
                    Profession = table.Column<string>(type: "text", nullable: true),
                    Occupation = table.Column<string>(type: "text", nullable: true),
                    StudyInstitution = table.Column<string>(type: "text", nullable: true),
                    HealthCondition = table.Column<string>(type: "text", nullable: true),
                    DependentsCount = table.Column<int>(type: "integer", nullable: false),
                    IsWillingToReturnToHomeland = table.Column<bool>(type: "boolean", nullable: false),
                    NeedsFinancialAssistance = table.Column<bool>(type: "boolean", nullable: false),
                    IsWillingToProvideFinancialAssistance = table.Column<bool>(type: "boolean", nullable: false),
                    HasPropertyInArtsakh = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_People", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "People");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:hstore", ",,");
        }
    }
}
