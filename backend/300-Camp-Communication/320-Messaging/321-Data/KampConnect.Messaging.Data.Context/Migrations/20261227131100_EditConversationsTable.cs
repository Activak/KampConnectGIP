using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampConnect.Messaging.Data.Context.Migrations
{
    /// <inheritdoc />
    public partial class EditConversationsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "conversation_audience",
                schema: "messaging",
                table: "msg_conversation",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_msg_conversation_camp_id_group_id_conversation_audience",
                schema: "messaging",
                table: "msg_conversation",
                columns: new[] { "camp_id", "group_id", "conversation_audience" },
                unique: true,
                filter: "\"conversation_audience\" IS NOT NULL")
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_msg_conversation_camp_id_group_id_conversation_audience",
                schema: "messaging",
                table: "msg_conversation");

            migrationBuilder.DropColumn(
                name: "conversation_audience",
                schema: "messaging",
                table: "msg_conversation");
        }
    }
}
