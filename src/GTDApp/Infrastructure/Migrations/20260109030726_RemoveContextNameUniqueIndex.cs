using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GTDApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RemoveContextNameUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Contexts_Name",
                table: "Contexts");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Contexts_Name",
                table: "Contexts",
                column: "Name",
                unique: true);
        }
    }
}
