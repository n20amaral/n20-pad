using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pad.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class PadOpens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pad_opens",
                columns: table => new
                {
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    opened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pad_opens", x => x.name);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pad_opens_opened_at",
                table: "pad_opens",
                column: "opened_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pad_opens");
        }
    }
}
