using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampConnect.Messaging.Data.Context.Migrations
{
    /// <inheritdoc />
    public partial class AddCampMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "msg_camp_guardian",
                schema: "messaging",
                columns: table => new
                {
                    participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    guardian_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_msg_camp_guardian", x => new { x.participant_id, x.guardian_user_id });
                });

            migrationBuilder.CreateTable(
                name: "msg_camp_participant",
                schema: "messaging",
                columns: table => new
                {
                    participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    group_id = table.Column<Guid>(type: "uuid", nullable: true),
                    child_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    group_changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_msg_camp_participant", x => x.participant_id);
                });

            migrationBuilder.CreateTable(
                name: "msg_camp_staff",
                schema: "messaging",
                columns: table => new
                {
                    staff_assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    group_id = table.Column<Guid>(type: "uuid", nullable: true),
                    staff_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_msg_camp_staff", x => x.staff_assignment_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_msg_camp_guardian_camp_id",
                schema: "messaging",
                table: "msg_camp_guardian",
                column: "camp_id");

            migrationBuilder.CreateIndex(
                name: "IX_msg_camp_guardian_guardian_user_id",
                schema: "messaging",
                table: "msg_camp_guardian",
                column: "guardian_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_msg_camp_participant_camp_id",
                schema: "messaging",
                table: "msg_camp_participant",
                column: "camp_id");

            migrationBuilder.CreateIndex(
                name: "IX_msg_camp_staff_camp_id",
                schema: "messaging",
                table: "msg_camp_staff",
                column: "camp_id");

            migrationBuilder.CreateIndex(
                name: "IX_msg_camp_staff_staff_user_id",
                schema: "messaging",
                table: "msg_camp_staff",
                column: "staff_user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "msg_camp_guardian",
                schema: "messaging");

            migrationBuilder.DropTable(
                name: "msg_camp_participant",
                schema: "messaging");

            migrationBuilder.DropTable(
                name: "msg_camp_staff",
                schema: "messaging");
        }
    }
}
