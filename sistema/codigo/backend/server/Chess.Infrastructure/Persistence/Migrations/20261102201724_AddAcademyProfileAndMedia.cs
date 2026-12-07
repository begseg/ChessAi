using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Chess.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAcademyProfileAndMedia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "reference");

            migrationBuilder.AddColumn<string>(
                name: "BannerPath",
                schema: "academy",
                table: "Academies",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CountryId",
                schema: "academy",
                table: "Academies",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LogoPath",
                schema: "academy",
                table: "Academies",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MobilePhone",
                schema: "academy",
                table: "Academies",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UpdatedAtUtc",
                schema: "academy",
                table: "Academies",
                type: "datetimeoffset",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)));

            migrationBuilder.AddColumn<string>(
                name: "WebsiteUrl",
                schema: "academy",
                table: "Academies",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "AcademyContacts",
                schema: "academy",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AcademyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FirstName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    MobilePhone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademyContacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AcademyContacts_Academies_AcademyId",
                        column: x => x.AcademyId,
                        principalSchema: "academy",
                        principalTable: "Academies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AcademyPaymentProfiles",
                schema: "academy",
                columns: table => new
                {
                    AcademyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    AccountHolder = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AccountNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    InterbankCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BinanceWallet = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademyPaymentProfiles", x => x.AcademyId);
                    table.ForeignKey(
                        name: "FK_AcademyPaymentProfiles_Academies_AcademyId",
                        column: x => x.AcademyId,
                        principalSchema: "academy",
                        principalTable: "Academies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Countries",
                schema: "reference",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FlagImagePath = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Countries", x => x.Id);
                });

            // Read-only legacy evidence contains this active País catalog entry.
            migrationBuilder.InsertData(
                schema: "reference",
                table: "Countries",
                columns: new[] { "Id", "Code", "Name", "FlagImagePath", "IsActive" },
                values: new object[] { new Guid("3b1b095a-a4f8-45b0-a4a8-35a46ab2ba87"), "000001", "Perú", null, true });

            migrationBuilder.CreateIndex(
                name: "IX_Academies_CountryId",
                schema: "academy",
                table: "Academies",
                column: "CountryId");

            migrationBuilder.CreateIndex(
                name: "IX_AcademyContacts_AcademyId_IsPrimary",
                schema: "academy",
                table: "AcademyContacts",
                columns: new[] { "AcademyId", "IsPrimary" },
                unique: true,
                filter: "[IsPrimary] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Countries_Code",
                schema: "reference",
                table: "Countries",
                column: "Code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Academies_Countries_CountryId",
                schema: "academy",
                table: "Academies",
                column: "CountryId",
                principalSchema: "reference",
                principalTable: "Countries",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Academies_Countries_CountryId",
                schema: "academy",
                table: "Academies");

            migrationBuilder.DeleteData(
                schema: "reference",
                table: "Countries",
                keyColumn: "Id",
                keyValue: new Guid("3b1b095a-a4f8-45b0-a4a8-35a46ab2ba87"));

            migrationBuilder.DropTable(
                name: "AcademyContacts",
                schema: "academy");

            migrationBuilder.DropTable(
                name: "AcademyPaymentProfiles",
                schema: "academy");

            migrationBuilder.DropTable(
                name: "Countries",
                schema: "reference");

            migrationBuilder.DropIndex(
                name: "IX_Academies_CountryId",
                schema: "academy",
                table: "Academies");

            migrationBuilder.DropColumn(
                name: "BannerPath",
                schema: "academy",
                table: "Academies");

            migrationBuilder.DropColumn(
                name: "CountryId",
                schema: "academy",
                table: "Academies");

            migrationBuilder.DropColumn(
                name: "LogoPath",
                schema: "academy",
                table: "Academies");

            migrationBuilder.DropColumn(
                name: "MobilePhone",
                schema: "academy",
                table: "Academies");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                schema: "academy",
                table: "Academies");

            migrationBuilder.DropColumn(
                name: "WebsiteUrl",
                schema: "academy",
                table: "Academies");
        }
    }
}
