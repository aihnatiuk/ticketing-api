using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Notification.Module.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "notification");

            migrationBuilder.CreateTable(
                name: "InboxMessages",
                schema: "notification",
                columns: table => new
                {
                    MessageId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Consumer = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProcessedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InboxMessages", x => new { x.MessageId, x.Consumer });
                }
            );

            migrationBuilder.CreateTable(
                name: "OutboundNotifications",
                schema: "notification",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    Channel = table.Column<short>(type: "smallint", nullable: false),
                    Recipient = table.Column<string>(
                        type: "varchar(320)",
                        unicode: false,
                        maxLength: 320,
                        nullable: false
                    ),
                    TemplateKey = table.Column<string>(
                        type: "varchar(100)",
                        unicode: false,
                        maxLength: 100,
                        nullable: false
                    ),
                    SourceId = table.Column<long>(type: "bigint", nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Status = table.Column<short>(type: "smallint", nullable: false),
                    Attempts = table.Column<int>(type: "int", nullable: false),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutboundNotifications", x => x.Id);
                }
            );

            migrationBuilder.CreateIndex(
                name: "IX_OutboundNotifications_Channel_TemplateKey_SourceId",
                schema: "notification",
                table: "OutboundNotifications",
                columns: new[] { "Channel", "TemplateKey", "SourceId" },
                unique: true
            );

            migrationBuilder.CreateIndex(
                name: "IX_OutboundNotifications_Status_NextAttemptAt",
                schema: "notification",
                table: "OutboundNotifications",
                columns: new[] { "Status", "NextAttemptAt" }
            );
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "InboxMessages", schema: "notification");

            migrationBuilder.DropTable(name: "OutboundNotifications", schema: "notification");
        }
    }
}
