using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GTDApp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SourceMetadataAndDeleteOnProcess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ActionItems_InboxItems_SourceInboxItemId",
                table: "ActionItems");

            migrationBuilder.DropIndex(
                name: "IX_InboxItems_IsProcessed",
                table: "InboxItems");

            migrationBuilder.DropIndex(
                name: "IX_InboxItems_IsProcessed_CapturedAt",
                table: "InboxItems");

            migrationBuilder.DropIndex(
                name: "IX_ActionItems_SourceInboxItemId",
                table: "ActionItems");

            migrationBuilder.DropColumn(
                name: "SourceInboxItemId",
                table: "SomedayMaybeItems");

            migrationBuilder.DropColumn(
                name: "SourceInboxItemId",
                table: "ReferenceItems");

            migrationBuilder.DropColumn(
                name: "IsProcessed",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "ProcessedAt",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "ProcessingOutcome",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "ResultingActionItemId",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "ResultingProjectId",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "SourceInboxItemId",
                table: "ActionItems");

            migrationBuilder.AddColumn<string>(
                name: "Source_ExternalId",
                table: "SomedayMaybeItems",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_ExternalSource",
                table: "SomedayMaybeItems",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_SourcePath",
                table: "SomedayMaybeItems",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_ExternalId",
                table: "ReferenceItems",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_ExternalSource",
                table: "ReferenceItems",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_SourcePath",
                table: "ReferenceItems",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_ExternalId",
                table: "Projects",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_ExternalSource",
                table: "Projects",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_SourcePath",
                table: "Projects",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_ExternalId",
                table: "ActionItems",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_ExternalSource",
                table: "ActionItems",
                type: "TEXT",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Source_SourcePath",
                table: "ActionItems",
                type: "TEXT",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_InboxItems_CapturedAt",
                table: "InboxItems",
                column: "CapturedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_InboxItems_CapturedAt",
                table: "InboxItems");

            migrationBuilder.DropColumn(
                name: "Source_ExternalId",
                table: "SomedayMaybeItems");

            migrationBuilder.DropColumn(
                name: "Source_ExternalSource",
                table: "SomedayMaybeItems");

            migrationBuilder.DropColumn(
                name: "Source_SourcePath",
                table: "SomedayMaybeItems");

            migrationBuilder.DropColumn(
                name: "Source_ExternalId",
                table: "ReferenceItems");

            migrationBuilder.DropColumn(
                name: "Source_ExternalSource",
                table: "ReferenceItems");

            migrationBuilder.DropColumn(
                name: "Source_SourcePath",
                table: "ReferenceItems");

            migrationBuilder.DropColumn(
                name: "Source_ExternalId",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "Source_ExternalSource",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "Source_SourcePath",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "Source_ExternalId",
                table: "ActionItems");

            migrationBuilder.DropColumn(
                name: "Source_ExternalSource",
                table: "ActionItems");

            migrationBuilder.DropColumn(
                name: "Source_SourcePath",
                table: "ActionItems");

            migrationBuilder.AddColumn<int>(
                name: "SourceInboxItemId",
                table: "SomedayMaybeItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceInboxItemId",
                table: "ReferenceItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsProcessed",
                table: "InboxItems",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "ProcessedAt",
                table: "InboxItems",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProcessingOutcome",
                table: "InboxItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResultingActionItemId",
                table: "InboxItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ResultingProjectId",
                table: "InboxItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceInboxItemId",
                table: "ActionItems",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_InboxItems_IsProcessed",
                table: "InboxItems",
                column: "IsProcessed");

            migrationBuilder.CreateIndex(
                name: "IX_InboxItems_IsProcessed_CapturedAt",
                table: "InboxItems",
                columns: new[] { "IsProcessed", "CapturedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_SourceInboxItemId",
                table: "ActionItems",
                column: "SourceInboxItemId");

            migrationBuilder.AddForeignKey(
                name: "FK_ActionItems_InboxItems_SourceInboxItemId",
                table: "ActionItems",
                column: "SourceInboxItemId",
                principalTable: "InboxItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
