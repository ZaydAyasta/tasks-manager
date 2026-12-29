using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nakama.Api.Migrations
{
    /// <inheritdoc />
    public partial class ProjectLeadershipAndTaskRequirements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "completion_instructions",
                table: "tasks",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "completion_requirement",
                table: "tasks",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "Review");

            migrationBuilder.CreateIndex(
                name: "ux_project_members_one_owner",
                table: "project_members",
                column: "project_id",
                unique: true,
                filter: "role = 'Owner'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_project_members_one_owner",
                table: "project_members");

            migrationBuilder.DropColumn(
                name: "completion_instructions",
                table: "tasks");

            migrationBuilder.DropColumn(
                name: "completion_requirement",
                table: "tasks");
        }
    }
}
