using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KABILIN.Migrations
{
    /// <inheritdoc />
    public partial class AddFuneralHomeProfileImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "LogoFileName",
                table: "FuneralHomes",
                type: "character varying(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FuneralHomePhotos",
                columns: table => new
                {
                    PhotoID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FuneralID = table.Column<int>(type: "integer", nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    StoredFileName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    UploadedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FuneralHomePhotos", x => x.PhotoID);
                    table.ForeignKey(
                        name: "FK_FuneralHomePhotos_FuneralHomes_FuneralID",
                        column: x => x.FuneralID,
                        principalTable: "FuneralHomes",
                        principalColumn: "FuneralID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FuneralHomePhotos_FuneralID_SortOrder",
                table: "FuneralHomePhotos",
                columns: new[] { "FuneralID", "SortOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FuneralHomePhotos");

            migrationBuilder.DropColumn(
                name: "LogoFileName",
                table: "FuneralHomes");
        }
    }
}
