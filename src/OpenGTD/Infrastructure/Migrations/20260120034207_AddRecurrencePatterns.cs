using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OpenGTD.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRecurrencePatterns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "RecurrencePatternId",
                table: "ActionItems",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "RecurrencePatterns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "gen_random_uuid()"),
                    Type = table.Column<int>(type: "integer", nullable: false),
                    Frequency = table.Column<int>(type: "integer", nullable: true),
                    FixedInterval = table.Column<int>(type: "integer", nullable: false),
                    DaysOfWeek = table.Column<int>(type: "integer", nullable: true),
                    DayOfMonth = table.Column<int>(type: "integer", nullable: true),
                    WeekOfMonth = table.Column<int>(type: "integer", nullable: true),
                    MonthOfYear = table.Column<int>(type: "integer", nullable: true),
                    IntervalValue = table.Column<int>(type: "integer", nullable: true),
                    IntervalUnit = table.Column<int>(type: "integer", nullable: true),
                    StartTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MaxOccurrences = table.Column<int>(type: "integer", nullable: true),
                    OccurrenceCount = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    TemplateTitle = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    TemplateDescription = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    TemplateContextId = table.Column<Guid>(type: "uuid", nullable: true),
                    TemplateProjectId = table.Column<Guid>(type: "uuid", nullable: true),
                    TemplatePriority = table.Column<int>(type: "integer", nullable: false),
                    TemplateEnergyLevel = table.Column<int>(type: "integer", nullable: true),
                    TemplateEstimatedMinutes = table.Column<int>(type: "integer", nullable: true),
                    TemplateIsNextAction = table.Column<bool>(type: "boolean", nullable: false),
                    CurrentActionItemId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ModifiedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    UserId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecurrencePatterns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecurrencePatterns_ActionItems_CurrentActionItemId",
                        column: x => x.CurrentActionItemId,
                        principalTable: "ActionItems",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_RecurrencePatterns_Contexts_TemplateContextId",
                        column: x => x.TemplateContextId,
                        principalTable: "Contexts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_RecurrencePatterns_Projects_TemplateProjectId",
                        column: x => x.TemplateProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActionItems_RecurrencePatternId",
                table: "ActionItems",
                column: "RecurrencePatternId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurrencePatterns_CurrentActionItemId",
                table: "RecurrencePatterns",
                column: "CurrentActionItemId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurrencePatterns_IsActive",
                table: "RecurrencePatterns",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_RecurrencePatterns_TemplateContextId",
                table: "RecurrencePatterns",
                column: "TemplateContextId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurrencePatterns_TemplateProjectId",
                table: "RecurrencePatterns",
                column: "TemplateProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_RecurrencePatterns_Type",
                table: "RecurrencePatterns",
                column: "Type");

            migrationBuilder.AddForeignKey(
                name: "FK_ActionItems_RecurrencePatterns_RecurrencePatternId",
                table: "ActionItems",
                column: "RecurrencePatternId",
                principalTable: "RecurrencePatterns",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ActionItems_RecurrencePatterns_RecurrencePatternId",
                table: "ActionItems");

            migrationBuilder.DropTable(
                name: "RecurrencePatterns");

            migrationBuilder.DropIndex(
                name: "IX_ActionItems_RecurrencePatternId",
                table: "ActionItems");

            migrationBuilder.DropColumn(
                name: "RecurrencePatternId",
                table: "ActionItems");
        }
    }
}
