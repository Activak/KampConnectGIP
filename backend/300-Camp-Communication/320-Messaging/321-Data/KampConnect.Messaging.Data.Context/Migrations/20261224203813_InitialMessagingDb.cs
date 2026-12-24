using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampConnect.Messaging.Data.Context.Migrations
{
    /// <inheritdoc />
    public partial class InitialMessagingDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "messaging");

            migrationBuilder.CreateTable(
                name: "msg_conversation",
                schema: "messaging",
                columns: table => new
                {
                    conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false),
                    conversation_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: true),
                    group_id = table.Column<Guid>(type: "uuid", nullable: true),
                    title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_message_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_msg_conversation", x => x.conversation_id);
                });

            migrationBuilder.CreateTable(
                name: "msg_conversation_participant",
                schema: "messaging",
                columns: table => new
                {
                    conversation_participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    joined_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    left_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_read_message_id = table.Column<Guid>(type: "uuid", nullable: true),
                    last_read_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_muted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_msg_conversation_participant", x => x.conversation_participant_id);
                    table.ForeignKey(
                        name: "FK_msg_conversation_participant_msg_conversation_conversation_~",
                        column: x => x.conversation_id,
                        principalSchema: "messaging",
                        principalTable: "msg_conversation",
                        principalColumn: "conversation_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "msg_message",
                schema: "messaging",
                columns: table => new
                {
                    message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    conversation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sender_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    sent_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    edited_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    deleted_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_msg_message", x => x.message_id);
                    table.ForeignKey(
                        name: "FK_msg_message_msg_conversation_conversation_id",
                        column: x => x.conversation_id,
                        principalSchema: "messaging",
                        principalTable: "msg_conversation",
                        principalColumn: "conversation_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_msg_conversation_tenant_id_camp_id",
                schema: "messaging",
                table: "msg_conversation",
                columns: new[] { "tenant_id", "camp_id" });

            migrationBuilder.CreateIndex(
                name: "IX_msg_conversation_participant_conversation_id_user_id",
                schema: "messaging",
                table: "msg_conversation_participant",
                columns: new[] { "conversation_id", "user_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_msg_conversation_participant_user_id",
                schema: "messaging",
                table: "msg_conversation_participant",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "IX_msg_message_conversation_id_sent_at",
                schema: "messaging",
                table: "msg_message",
                columns: new[] { "conversation_id", "sent_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "msg_conversation_participant",
                schema: "messaging");

            migrationBuilder.DropTable(
                name: "msg_message",
                schema: "messaging");

            migrationBuilder.DropTable(
                name: "msg_conversation",
                schema: "messaging");
        }
    }
}
