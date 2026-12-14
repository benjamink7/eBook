using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace eBook.Services.Migrations
{
    /// <inheritdoc />
    public partial class ReadingActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "FinishedAt",
                table: "ReadingProgresses",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReadingActivities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReadDate = table.Column<DateTime>(type: "date", nullable: false),
                    UserId = table.Column<int>(type: "int", nullable: false),
                    BookId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReadingActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReadingActivities_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ReadingActivities_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ReadingActivities_BookId_ReadDate",
                table: "ReadingActivities",
                columns: new[] { "BookId", "ReadDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ReadingActivities_UserId_BookId_ReadDate",
                table: "ReadingActivities",
                columns: new[] { "UserId", "BookId", "ReadDate" },
                unique: true);

            // Postojeci napredak citanja se prenosi kao jedan zapis po korisniku i knjizi (datum zadnjeg citanja).
            migrationBuilder.Sql(
                "INSERT INTO ReadingActivities (UserId, BookId, ReadDate) " +
                "SELECT UserId, BookId, CAST(LastReadAt AS date) FROM ReadingProgresses");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ReadingActivities");

            migrationBuilder.DropColumn(
                name: "FinishedAt",
                table: "ReadingProgresses");
        }
    }
}
