using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace KABILIN.Migrations
{
    /// <inheritdoc />
    public partial class AddFuneralHomeImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FuneralHomeImages",
                columns: table => new
                {
                    ImageID = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FuneralID = table.Column<int>(type: "integer", nullable: false),
                    StoredFileName = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FuneralHomeFuneralID = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FuneralHomeImages", x => x.ImageID);
                    table.ForeignKey(
                        name: "FK_FuneralHomeImages_FuneralHomes_FuneralHomeFuneralID",
                        column: x => x.FuneralHomeFuneralID,
                        principalTable: "FuneralHomes",
                        principalColumn: "FuneralID");
                    table.ForeignKey(
                        name: "FK_FuneralHomeImages_FuneralHomes_FuneralID",
                        column: x => x.FuneralID,
                        principalTable: "FuneralHomes",
                        principalColumn: "FuneralID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FuneralHomeImages_FuneralHomeFuneralID",
                table: "FuneralHomeImages",
                column: "FuneralHomeFuneralID");

            migrationBuilder.CreateIndex(
                name: "IX_FuneralHomeImages_FuneralID_SortOrder",
                table: "FuneralHomeImages",
                columns: new[] { "FuneralID", "SortOrder" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FuneralHomeImages");
        }
    }
}
