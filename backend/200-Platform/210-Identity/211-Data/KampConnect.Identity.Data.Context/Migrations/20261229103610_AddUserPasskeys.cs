using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampConnect.Identity.Data.Context.Migrations
{
    /// <inheritdoc />
    public partial class AddUserPasskeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sec_user_passkey",
                schema: "users",
                columns: table => new
                {
                    user_passkey_id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    credential_id = table.Column<byte[]>(type: "varbinary(1023)", maxLength: 1023, nullable: false),
                    public_key = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    sign_count = table.Column<long>(type: "bigint", nullable: false),
                    aaguid = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    transports = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    is_backup_eligible = table.Column<bool>(type: "bit", nullable: false),
                    is_backed_up = table.Column<bool>(type: "bit", nullable: false),
                    name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    last_used = table.Column<DateTime>(type: "datetime2", nullable: true),
                    creation_timestamp = table.Column<DateTime>(type: "datetime2", nullable: false),
                    modification_timestamp = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sec_user_passkey", x => x.user_passkey_id);
                    table.ForeignKey(
                        name: "FK_sec_user_passkey_sec_user_user_id",
                        column: x => x.user_id,
                        principalSchema: "users",
                        principalTable: "sec_user",
                        principalColumn: "user_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_sec_user_passkey_credential_id",
                schema: "users",
                table: "sec_user_passkey",
                column: "credential_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sec_user_passkey_user_id",
                schema: "users",
                table: "sec_user_passkey",
                column: "user_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "sec_user_passkey",
                schema: "users");
        }
    }
}
