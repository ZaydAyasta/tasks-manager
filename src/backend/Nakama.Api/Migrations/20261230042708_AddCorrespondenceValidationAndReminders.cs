using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nakama.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCorrespondenceValidationAndReminders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "project_mail_observations",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "project_mail_reminders",
                columns: table => new
                {
                    MailId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RecipientId = table.Column<Guid>(type: "uuid", nullable: true),
                    DueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Postponed = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_mail_reminders", x => new { x.MailId, x.Kind });
                    table.ForeignKey(
                        name: "FK_project_mail_reminders_project_mail_MailId",
                        column: x => x.MailId,
                        principalTable: "project_mail",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_project_mail_reminders_users_RecipientId",
                        column: x => x.RecipientId,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_mail_review_rules",
                columns: table => new
                {
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Required = table.Column<bool>(type: "boolean", nullable: false),
                    ValidatorMemberId = table.Column<Guid>(type: "uuid", nullable: true),
                    BackupMemberId = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_mail_review_rules", x => new { x.ProjectId, x.Kind });
                    table.ForeignKey(
                        name: "FK_project_mail_review_rules_project_members_BackupMemberId",
                        column: x => x.BackupMemberId,
                        principalTable: "project_members",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_project_mail_review_rules_project_members_ValidatorMemberId",
                        column: x => x.ValidatorMemberId,
                        principalTable: "project_members",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_project_mail_review_rules_projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "project_mail_reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MailId = table.Column<Guid>(type: "uuid", nullable: false),
                    ObservationId = table.Column<Guid>(type: "uuid", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Action = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    PreviousText = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_mail_reviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_project_mail_reviews_project_mail_MailId",
                        column: x => x.MailId,
                        principalTable: "project_mail",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_project_mail_reviews_project_mail_observations_ObservationId",
                        column: x => x.ObservationId,
                        principalTable: "project_mail_observations",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_project_mail_reviews_users_ActorId",
                        column: x => x.ActorId,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_reminders_DueAt",
                table: "project_mail_reminders",
                column: "DueAt",
                filter: "\"ProcessedAt\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_reminders_RecipientId",
                table: "project_mail_reminders",
                column: "RecipientId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_review_rules_BackupMemberId",
                table: "project_mail_review_rules",
                column: "BackupMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_review_rules_ValidatorMemberId",
                table: "project_mail_review_rules",
                column: "ValidatorMemberId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_reviews_ActorId",
                table: "project_mail_reviews",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_reviews_MailId_ObservationId_Revision",
                table: "project_mail_reviews",
                columns: new[] { "MailId", "ObservationId", "Revision" });

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_reviews_ObservationId",
                table: "project_mail_reviews",
                column: "ObservationId");

            migrationBuilder.Sql("""
                INSERT INTO project_mail_reminders ("MailId", "Kind", "RecipientId", "DueAt", "Postponed")
                SELECT mail."Id", slot.kind,
                       CASE WHEN slot.kind = 'LeadExpiry' THEN NULL ELSE mail."ResponsibleId" END,
                       slot.due_at, FALSE
                  FROM project_mail AS mail
                  JOIN projects AS project ON project.id = mail."ProjectId"
                  CROSS JOIN LATERAL (VALUES
                    ('Advance', (mail."DueDate"::timestamp - INTERVAL '1 day' + INTERVAL '14 hours') AT TIME ZONE 'UTC'),
                    ('Expiry', mail."DeadlineUtc"),
                    ('LeadExpiry', mail."DeadlineUtc")
                  ) AS slot(kind, due_at)
                 WHERE mail."RespondedAt" IS NULL
                   AND mail."DeadlineUtc" IS NOT NULL
                   AND project.status IN ('Active', 'Paused')
                   AND (slot.kind <> 'Advance' OR slot.due_at > CURRENT_TIMESTAMP);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "project_mail_reminders");

            migrationBuilder.DropTable(
                name: "project_mail_review_rules");

            migrationBuilder.DropTable(
                name: "project_mail_reviews");

            migrationBuilder.DropColumn(
                name: "Version",
                table: "project_mail_observations");
        }
    }
}
