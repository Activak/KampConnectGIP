using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampConnect.Camp.Data.Context.Migrations
{
    /// <inheritdoc />
    public partial class AddCampInviteCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "cmp_invite_code",
                schema: "camp",
                columns: table => new
                {
                    invite_code_id = table.Column<Guid>(type: "uuid", nullable: false),
                    camp_id = table.Column<Guid>(type: "uuid", nullable: false),
                    purpose = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    max_uses = table.Column<int>(type: "integer", nullable: true),
                    use_count = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    expires_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revoked_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revoked_by_user_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cmp_invite_code", x => x.invite_code_id);
                    table.ForeignKey(
                        name: "FK_cmp_invite_code_cmp_camp_camp_id",
                        column: x => x.camp_id,
                        principalSchema: "camp",
                        principalTable: "cmp_camp",
                        principalColumn: "camp_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_cmp_invite_code_camp_id_purpose",
                schema: "camp",
                table: "cmp_invite_code",
                columns: new[] { "camp_id", "purpose" });

            migrationBuilder.CreateIndex(
                name: "IX_cmp_invite_code_code",
                schema: "camp",
                table: "cmp_invite_code",
                column: "code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cmp_invite_code",
                schema: "camp");
        }
    }
}
