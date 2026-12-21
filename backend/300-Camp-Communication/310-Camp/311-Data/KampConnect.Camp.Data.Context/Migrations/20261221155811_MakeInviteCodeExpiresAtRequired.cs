using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KampConnect.Camp.Data.Context.Migrations
{
    /// <inheritdoc />
    public partial class MakeInviteCodeExpiresAtRequired : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bestaande codes zonder vervaldatum: standaard één jaar na het aanmaken
            migrationBuilder.Sql("UPDATE camp.cmp_invite_code SET expires_at = created_at + interval '1 year' WHERE expires_at IS NULL;");

            migrationBuilder.AlterColumn<DateTime>(
                name: "expires_at",
                schema: "camp",
                table: "cmp_invite_code",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<DateTime>(
                name: "expires_at",
                schema: "camp",
                table: "cmp_invite_code",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");
        }
    }
}
