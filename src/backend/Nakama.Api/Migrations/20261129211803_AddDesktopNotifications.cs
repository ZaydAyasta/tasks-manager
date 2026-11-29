using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Nakama.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDesktopNotifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "desktop_deliveries",
                columns: table => new
                {
                    NotificationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SubscriptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    DueAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_desktop_deliveries", x => new { x.NotificationId, x.SubscriptionId });
                    table.ForeignKey(
                        name: "FK_desktop_deliveries_notifications_NotificationId",
                        column: x => x.NotificationId,
                        principalTable: "notifications",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "desktop_subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SessionFingerprint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SecurityVersion = table.Column<int>(type: "integer", nullable: false),
                    EndpointHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Endpoint = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    PublicKey = table.Column<string>(type: "character varying(87)", maxLength: 87, nullable: false),
                    AuthSecret = table.Column<string>(type: "character varying(22)", maxLength: 22, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_desktop_subscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_desktop_subscriptions_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_desktop_deliveries_DueAt",
                table: "desktop_deliveries",
                column: "DueAt");

            migrationBuilder.CreateIndex(
                name: "IX_desktop_subscriptions_EndpointHash",
                table: "desktop_subscriptions",
                column: "EndpointHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_desktop_subscriptions_SessionFingerprint",
                table: "desktop_subscriptions",
                column: "SessionFingerprint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_desktop_subscriptions_UserId",
                table: "desktop_subscriptions",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "desktop_deliveries");

            migrationBuilder.DropTable(
                name: "desktop_subscriptions");
        }
    }
}
