using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GTDApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSomedayMaybeItemIdToAttachment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SomedayMaybeItemId",
                table: "Attachments",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attachments_SomedayMaybeItemId",
                table: "Attachments",
                column: "SomedayMaybeItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_Attachments_SomedayMaybeItems_SomedayMaybeItemId",
                table: "Attachments",
                column: "SomedayMaybeItemId",
                principalTable: "SomedayMaybeItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Attachments_SomedayMaybeItems_SomedayMaybeItemId",
                table: "Attachments");

            migrationBuilder.DropIndex(
                name: "IX_Attachments_SomedayMaybeItemId",
                table: "Attachments");

            migrationBuilder.DropColumn(
                name: "SomedayMaybeItemId",
                table: "Attachments");
        }
    }
}
