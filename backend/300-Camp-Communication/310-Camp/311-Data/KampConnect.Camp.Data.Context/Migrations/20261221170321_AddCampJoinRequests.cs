using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampConnect.Camp.Data.Context.Migrations
{
    /// <inheritdoc />
    public partial class AddCampJoinRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cmp_join_request",
                schema: "camp",
                columns: table => new
                {
                    join_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invite_code_id = table.Column<Guid>(type: "uuid", nullable: false),
                    guardian_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    child_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    child_display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    child_birth_date = table.Column<DateOnly>(type: "date", nullable: true),
                    status = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    requested_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    decided_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    decided_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    participant_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_join_request", x => x.join_request_id);
                    table.ForeignKey(
                        name: "FK_cmp_join_request_cmp_camp_camp_id",
                        column: x => x.camp_id,
                        principalSchema: "camp",
                        principalTable: "cmp_camp",
                        principalColumn: "camp_id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_cmp_join_request_cmp_invite_code_invite_code_id",
                        column: x => x.invite_code_id,
                        principalSchema: "camp",
                        principalTable: "cmp_invite_code",
                        principalColumn: "invite_code_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cmp_join_request_camp_id_child_user_id",
                schema: "camp",
                table: "cmp_join_request",
                columns: new[] { "camp_id", "child_user_id" },
                unique: true,
                filter: "status = 'pending'");

            migrationBuilder.CreateIndex(
                name: "IX_cmp_join_request_camp_id_status",
                schema: "camp",
                table: "cmp_join_request",
                columns: new[] { "camp_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_cmp_join_request_invite_code_id",
                schema: "camp",
                table: "cmp_join_request",
                column: "invite_code_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cmp_join_request",
                schema: "camp");
        }
    }
}
