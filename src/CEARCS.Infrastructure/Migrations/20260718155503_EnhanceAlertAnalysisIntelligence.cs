using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CEARCS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EnhanceAlertAnalysisIntelligence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "EscalationRisks",
                table: "AlertAnalyses",
                type: "jsonb",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "LikelyCauses",
                table: "AlertAnalyses",
                type: "jsonb",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ResponderPrecautions",
                table: "AlertAnalyses",
                type: "jsonb",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ResponseUrgency",
                table: "AlertAnalyses",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EscalationRisks",
                table: "AlertAnalyses");

            migrationBuilder.DropColumn(
                name: "LikelyCauses",
                table: "AlertAnalyses");

            migrationBuilder.DropColumn(
                name: "ResponderPrecautions",
                table: "AlertAnalyses");

            migrationBuilder.DropColumn(
                name: "ResponseUrgency",
                table: "AlertAnalyses");
        }
    }
}
