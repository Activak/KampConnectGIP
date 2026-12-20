using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampConnect.Camp.Data.Context.Migrations
{
    /// <inheritdoc />
    public partial class InitialCampDb : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "camp");

            migrationBuilder.CreateTable(
                name: "cmp_camp",
                schema: "camp",
                columns: table => new
                {
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tenant_id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    location = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    age_min = table.Column<int>(type: "integer", nullable: true),
                    age_max = table.Column<int>(type: "integer", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    is_published = table.Column<bool>(type: "boolean", nullable: false),
                    published_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_camp", x => x.camp_id);
                });

            migrationBuilder.CreateTable(
                name: "cmp_outbox_message",
                schema: "camp",
                columns: table => new
                {
                    outbox_message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    occurred_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    published_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_outbox_message", x => x.outbox_message_id);
                });

            migrationBuilder.CreateTable(
                name: "cmp_processed_event",
                schema: "camp",
                columns: table => new
                {
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    processed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_processed_event", x => x.event_id);
                });

            migrationBuilder.CreateTable(
                name: "cmp_user_snapshot",
                schema: "camp",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    birth_date = table.Column<DateOnly>(type: "date", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_user_snapshot", x => x.user_id);
                });

            migrationBuilder.CreateTable(
                name: "cmp_camp_status_history",
                schema: "camp",
                columns: table => new
                {
                    camp_status_history_id = table.Column<Guid>(type: "uuid", nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    to_status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_camp_status_history", x => x.camp_status_history_id);
                    table.ForeignKey(
                        name: "FK_cmp_camp_status_history_cmp_camp_camp_id",
                        column: x => x.camp_id,
                        principalSchema: "camp",
                        principalTable: "cmp_camp",
                        principalColumn: "camp_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cmp_group",
                schema: "camp",
                columns: table => new
                {
                    group_id = table.Column<Guid>(type: "uuid", nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    age_min = table.Column<int>(type: "integer", nullable: true),
                    age_max = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_group", x => x.group_id);
                    table.ForeignKey(
                        name: "FK_cmp_group_cmp_camp_camp_id",
                        column: x => x.camp_id,
                        principalSchema: "camp",
                        principalTable: "cmp_camp",
                        principalColumn: "camp_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "cmp_activity",
                schema: "camp",
                columns: table => new
                {
                    activity_id = table.Column<Guid>(type: "uuid", nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    group_id = table.Column<Guid>(type: "uuid", nullable: true),
                    title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    starts_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ends_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_activity", x => x.activity_id);
                    table.ForeignKey(
                        name: "FK_cmp_activity_cmp_camp_camp_id",
                        column: x => x.camp_id,
                        principalSchema: "camp",
                        principalTable: "cmp_camp",
                        principalColumn: "camp_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_cmp_activity_cmp_group_group_id",
                        column: x => x.group_id,
                        principalSchema: "camp",
                        principalTable: "cmp_group",
                        principalColumn: "group_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "cmp_participant",
                schema: "camp",
                columns: table => new
                {
                    participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    group_id = table.Column<Guid>(type: "uuid", nullable: true),
                    child_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    joined_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    left_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_participant", x => x.participant_id);
                    table.ForeignKey(
                        name: "FK_cmp_participant_cmp_camp_camp_id",
                        column: x => x.camp_id,
                        principalSchema: "camp",
                        principalTable: "cmp_camp",
                        principalColumn: "camp_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_cmp_participant_cmp_group_group_id",
                        column: x => x.group_id,
                        principalSchema: "camp",
                        principalTable: "cmp_group",
                        principalColumn: "group_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "cmp_staff_assignment",
                schema: "camp",
                columns: table => new
                {
                    staff_assignment_id = table.Column<Guid>(type: "uuid", nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    group_id = table.Column<Guid>(type: "uuid", nullable: true),
                    staff_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    staff_role = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    assigned_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_staff_assignment", x => x.staff_assignment_id);
                    table.ForeignKey(
                        name: "FK_cmp_staff_assignment_cmp_camp_camp_id",
                        column: x => x.camp_id,
                        principalSchema: "camp",
                        principalTable: "cmp_camp",
                        principalColumn: "camp_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_cmp_staff_assignment_cmp_group_group_id",
                        column: x => x.group_id,
                        principalSchema: "camp",
                        principalTable: "cmp_group",
                        principalColumn: "group_id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "cmp_participant_guardian_scope",
                schema: "camp",
                columns: table => new
                {
                    participant_guardian_scope_id = table.Column<Guid>(type: "uuid", nullable: false),
                    participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    guardian_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    in_scope_since = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    in_scope_until = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_participant_guardian_scope", x => x.participant_guardian_scope_id);
                    table.ForeignKey(
                        name: "FK_cmp_participant_guardian_scope_cmp_participant_participant_~",
                        column: x => x.participant_id,
                        principalSchema: "camp",
                        principalTable: "cmp_participant",
                        principalColumn: "participant_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cmp_activity_camp_id_starts_at",
                schema: "camp",
                table: "cmp_activity",
                columns: new[] { "camp_id", "starts_at" });

            migrationBuilder.CreateIndex(
                name: "IX_cmp_activity_group_id",
                schema: "camp",
                table: "cmp_activity",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "IX_cmp_camp_tenant_id_start_date",
                schema: "camp",
                table: "cmp_camp",
                columns: new[] { "tenant_id", "start_date" });

            migrationBuilder.CreateIndex(
                name: "IX_cmp_camp_status_history_camp_id",
                schema: "camp",
                table: "cmp_camp_status_history",
                column: "camp_id");

            migrationBuilder.CreateIndex(
                name: "IX_cmp_group_camp_id",
                schema: "camp",
                table: "cmp_group",
                column: "camp_id");

            migrationBuilder.CreateIndex(
                name: "IX_cmp_outbox_message_occurred_at",
                schema: "camp",
                table: "cmp_outbox_message",
                column: "occurred_at",
                filter: "published_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_cmp_participant_camp_id_child_user_id",
                schema: "camp",
                table: "cmp_participant",
                columns: new[] { "camp_id", "child_user_id" },
                unique: true,
                filter: "is_active");

            migrationBuilder.CreateIndex(
                name: "IX_cmp_participant_group_id",
                schema: "camp",
                table: "cmp_participant",
                column: "group_id");

            migrationBuilder.CreateIndex(
                name: "IX_cmp_participant_guardian_scope_guardian_user_id_is_active",
                schema: "camp",
                table: "cmp_participant_guardian_scope",
                columns: new[] { "guardian_user_id", "is_active" });

            migrationBuilder.CreateIndex(
                name: "IX_cmp_participant_guardian_scope_participant_id",
                schema: "camp",
                table: "cmp_participant_guardian_scope",
                column: "participant_id");

            migrationBuilder.CreateIndex(
                name: "IX_cmp_staff_assignment_camp_id_staff_user_id",
                schema: "camp",
                table: "cmp_staff_assignment",
                columns: new[] { "camp_id", "staff_user_id" });

            migrationBuilder.CreateIndex(
                name: "IX_cmp_staff_assignment_group_id",
                schema: "camp",
                table: "cmp_staff_assignment",
                column: "group_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cmp_activity",
                schema: "camp");

            migrationBuilder.DropTable(
                name: "cmp_camp_status_history",
                schema: "camp");

            migrationBuilder.DropTable(
                name: "cmp_outbox_message",
                schema: "camp");

            migrationBuilder.DropTable(
                name: "cmp_participant_guardian_scope",
                schema: "camp");

            migrationBuilder.DropTable(
                name: "cmp_processed_event",
                schema: "camp");

            migrationBuilder.DropTable(
                name: "cmp_staff_assignment",
                schema: "camp");

            migrationBuilder.DropTable(
                name: "cmp_user_snapshot",
                schema: "camp");

            migrationBuilder.DropTable(
                name: "cmp_participant",
                schema: "camp");

            migrationBuilder.DropTable(
                name: "cmp_group",
                schema: "camp");

            migrationBuilder.DropTable(
                name: "cmp_camp",
                schema: "camp");
        }
    }
}
