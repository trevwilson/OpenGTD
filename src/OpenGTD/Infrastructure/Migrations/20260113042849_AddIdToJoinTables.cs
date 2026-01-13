using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpenGTD.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIdToJoinTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_TaskDependencies",
                table: "TaskDependencies");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ReferenceTags",
                table: "ReferenceTags");

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "TaskDependencies",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddColumn<Guid>(
                name: "Id",
                table: "ReferenceTags",
                type: "uuid",
                nullable: false,
                defaultValueSql: "gen_random_uuid()");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TaskDependencies",
                table: "TaskDependencies",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ReferenceTags",
                table: "ReferenceTags",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_TaskDependencies_DependentTaskId_PrerequisiteTaskId",
                table: "TaskDependencies",
                columns: new[] { "DependentTaskId", "PrerequisiteTaskId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ReferenceTags_ReferenceItemId_TagId",
                table: "ReferenceTags",
                columns: new[] { "ReferenceItemId", "TagId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_TaskDependencies",
                table: "TaskDependencies");

            migrationBuilder.DropIndex(
                name: "IX_TaskDependencies_DependentTaskId_PrerequisiteTaskId",
                table: "TaskDependencies");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ReferenceTags",
                table: "ReferenceTags");

            migrationBuilder.DropIndex(
                name: "IX_ReferenceTags_ReferenceItemId_TagId",
                table: "ReferenceTags");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "TaskDependencies");

            migrationBuilder.DropColumn(
                name: "Id",
                table: "ReferenceTags");

            migrationBuilder.AddPrimaryKey(
                name: "PK_TaskDependencies",
                table: "TaskDependencies",
                columns: new[] { "DependentTaskId", "PrerequisiteTaskId" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_ReferenceTags",
                table: "ReferenceTags",
                columns: new[] { "ReferenceItemId", "TagId" });
        }
    }
}
