using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pad.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class PadsUpdatedAtIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_pads_updated_at",
                table: "pads",
                column: "updated_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_pads_updated_at",
                table: "pads");
        }
    }
}
