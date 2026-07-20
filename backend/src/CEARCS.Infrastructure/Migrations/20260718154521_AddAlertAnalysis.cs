using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CEARCS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAlertAnalysis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AlertAnalyses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmergencyAlertId = table.Column<Guid>(type: "uuid", nullable: false),
                    Classification = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Severity = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Confidence = table.Column<double>(type: "double precision", nullable: false),
                    Priority = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Hazards = table.Column<string>(type: "jsonb", nullable: false),
                    FirstAidSteps = table.Column<string>(type: "jsonb", nullable: false),
                    IncidentSummary = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    DispatcherBrief = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    RecommendedUnits = table.Column<string>(type: "jsonb", nullable: false),
                    RequiresImmediateEvacuation = table.Column<bool>(type: "boolean", nullable: false),
                    SuggestedCategory = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsAvailable = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertAnalyses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AlertAnalyses_EmergencyAlerts_EmergencyAlertId",
                        column: x => x.EmergencyAlertId,
                        principalTable: "EmergencyAlerts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlertAnalyses_EmergencyAlertId",
                table: "AlertAnalyses",
                column: "EmergencyAlertId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlertAnalyses");
        }
    }
}
