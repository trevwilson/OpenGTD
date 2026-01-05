using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GTDApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddReferenceItemAttachments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ReferenceItemId",
                table: "Attachments",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Attachments_ReferenceItemId",
                table: "Attachments",
                column: "ReferenceItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_Attachments_ReferenceItems_ReferenceItemId",
                table: "Attachments",
                column: "ReferenceItemId",
                principalTable: "ReferenceItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Attachments_ReferenceItems_ReferenceItemId",
                table: "Attachments");

            migrationBuilder.DropIndex(
                name: "IX_Attachments_ReferenceItemId",
                table: "Attachments");

            migrationBuilder.DropColumn(
                name: "ReferenceItemId",
                table: "Attachments");
        }
    }
}
