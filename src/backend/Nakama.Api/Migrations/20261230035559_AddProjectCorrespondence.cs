using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nakama.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectCorrespondence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "project_mail",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ProjectId = table.Column<Guid>(type: "uuid", nullable: false),
                    Subject = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    SenderName = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    SenderEmail = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    ExternalReference = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: true),
                    Summary = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Area = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RegisteredById = table.Column<Guid>(type: "uuid", nullable: false),
                    RegisteredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ResponsibleId = table.Column<Guid>(type: "uuid", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DueTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    DeadlineUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RespondedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_mail", x => x.Id);
                    table.ForeignKey(
                        name: "FK_project_mail_projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "projects",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_project_mail_users_RegisteredById",
                        column: x => x.RegisteredById,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_project_mail_users_ResponsibleId",
                        column: x => x.ResponsibleId,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_mail_permissions",
                columns: table => new
                {
                    ProjectMemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    CanRegister = table.Column<bool>(type: "boolean", nullable: false),
                    CanReassign = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_mail_permissions", x => x.ProjectMemberId);
                    table.ForeignKey(
                        name: "FK_project_mail_permissions_project_members_ProjectMemberId",
                        column: x => x.ProjectMemberId,
                        principalTable: "project_members",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "project_mail_attachments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MailId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                    StoredFileName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    UploadedById = table.Column<Guid>(type: "uuid", nullable: false),
                    UploadedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_mail_attachments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_project_mail_attachments_project_mail_MailId",
                        column: x => x.MailId,
                        principalTable: "project_mail",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_project_mail_attachments_users_UploadedById",
                        column: x => x.UploadedById,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_mail_history",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MailId = table.Column<Guid>(type: "uuid", nullable: false),
                    Event = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ActorId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Details = table.Column<string>(type: "jsonb", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_mail_history", x => x.Id);
                    table.ForeignKey(
                        name: "FK_project_mail_history_project_mail_MailId",
                        column: x => x.MailId,
                        principalTable: "project_mail",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_project_mail_history_users_ActorId",
                        column: x => x.ActorId,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_mail_dispatches",
                columns: table => new
                {
                    MailId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Recipient = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                    Summary = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EvidenceReference = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    EvidenceAttachmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    RegisteredById = table.Column<Guid>(type: "uuid", nullable: false),
                    RegisteredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_mail_dispatches", x => new { x.MailId, x.Kind });
                    table.ForeignKey(
                        name: "FK_project_mail_dispatches_project_mail_MailId",
                        column: x => x.MailId,
                        principalTable: "project_mail",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_project_mail_dispatches_project_mail_attachments_EvidenceAt~",
                        column: x => x.EvidenceAttachmentId,
                        principalTable: "project_mail_attachments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_project_mail_dispatches_users_RegisteredById",
                        column: x => x.RegisteredById,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "project_mail_observations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MailId = table.Column<Guid>(type: "uuid", nullable: false),
                    Description = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    ResponsibleId = table.Column<Guid>(type: "uuid", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DueTime = table.Column<TimeOnly>(type: "time without time zone", nullable: true),
                    DeadlineUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AttachmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    TaskId = table.Column<Guid>(type: "uuid", nullable: true),
                    RegisteredById = table.Column<Guid>(type: "uuid", nullable: false),
                    RegisteredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedById = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_project_mail_observations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_project_mail_observations_project_mail_MailId",
                        column: x => x.MailId,
                        principalTable: "project_mail",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_project_mail_observations_project_mail_attachments_Attachme~",
                        column: x => x.AttachmentId,
                        principalTable: "project_mail_attachments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_project_mail_observations_tasks_TaskId",
                        column: x => x.TaskId,
                        principalTable: "tasks",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_project_mail_observations_users_RegisteredById",
                        column: x => x.RegisteredById,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_project_mail_observations_users_ResolvedById",
                        column: x => x.ResolvedById,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_project_mail_observations_users_ResponsibleId",
                        column: x => x.ResponsibleId,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_ProjectId_ReceivedAt_Id",
                table: "project_mail",
                columns: new[] { "ProjectId", "ReceivedAt", "Id" },
                descending: new[] { false, true, true });

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_RegisteredById",
                table: "project_mail",
                column: "RegisteredById");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_ResponsibleId",
                table: "project_mail",
                column: "ResponsibleId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_attachments_MailId",
                table: "project_mail_attachments",
                column: "MailId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_attachments_StoredFileName",
                table: "project_mail_attachments",
                column: "StoredFileName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_attachments_UploadedById",
                table: "project_mail_attachments",
                column: "UploadedById");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_dispatches_EvidenceAttachmentId",
                table: "project_mail_dispatches",
                column: "EvidenceAttachmentId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_dispatches_RegisteredById",
                table: "project_mail_dispatches",
                column: "RegisteredById");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_history_ActorId",
                table: "project_mail_history",
                column: "ActorId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_history_MailId_CreatedAt",
                table: "project_mail_history",
                columns: new[] { "MailId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_observations_AttachmentId",
                table: "project_mail_observations",
                column: "AttachmentId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_observations_MailId",
                table: "project_mail_observations",
                column: "MailId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_observations_RegisteredById",
                table: "project_mail_observations",
                column: "RegisteredById");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_observations_ResolvedById",
                table: "project_mail_observations",
                column: "ResolvedById");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_observations_ResponsibleId",
                table: "project_mail_observations",
                column: "ResponsibleId");

            migrationBuilder.CreateIndex(
                name: "IX_project_mail_observations_TaskId",
                table: "project_mail_observations",
                column: "TaskId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "project_mail_dispatches");

            migrationBuilder.DropTable(
                name: "project_mail_history");

            migrationBuilder.DropTable(
                name: "project_mail_observations");

            migrationBuilder.DropTable(
                name: "project_mail_permissions");

            migrationBuilder.DropTable(
                name: "project_mail_attachments");

            migrationBuilder.DropTable(
                name: "project_mail");
        }
    }
}
