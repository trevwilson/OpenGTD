using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GTDApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInboxItemSuggestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PendingProjectName",
                table: "InboxItems",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RawTitle",
                table: "InboxItems",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SuggestedContextId",
                table: "InboxItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SuggestedDestination",
                table: "InboxItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "SuggestedDueDate",
                table: "InboxItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SuggestedPriority",
                table: "InboxItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SuggestedProjectId",
                table: "InboxItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SuggestedTimeMinutes",
                table: "InboxItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_InboxItems_SuggestedContextId",
                table: "InboxItems",
                column: "SuggestedContextId");

            migrationBuilder.CreateIndex(
                name: "IX_InboxItems_SuggestedProjectId",
                table: "InboxItems",
                column: "SuggestedProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_InboxItems_Contexts_SuggestedContextId",
                table: "InboxItems",
                column: "SuggestedContextId",
                principalTable: "Contexts",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_InboxItems_Projects_SuggestedProjectId",
                table: "InboxItems",
                column: "SuggestedProjectId",
                principalTable: "Projects",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InboxItems_Contexts_SuggestedContextId",
                table: "InboxItems");

            migrationBuilder.DropForeignKey(
                name: "FK_InboxItems_Projects_SuggestedProjectId",
                table: "InboxItems");

            migrationBuilder.DropIndex(
                name: "IX_InboxItems_SuggestedContextId",
                table: "InboxItems");

            migrationBuilder.DropIndex(
                name: "IX_InboxItems_SuggestedProjectId",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "PendingProjectName",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "RawTitle",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "SuggestedContextId",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "SuggestedDestination",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "SuggestedDueDate",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "SuggestedPriority",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "SuggestedProjectId",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "SuggestedTimeMinutes",
                table: "InboxItems");
        }
    }
}
