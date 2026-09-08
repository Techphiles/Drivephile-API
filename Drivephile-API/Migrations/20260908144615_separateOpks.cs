using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drivephile_API.Migrations
{
    /// <inheritdoc />
    public partial class separateOpks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_keyBundle_UserId",
                table: "keyBundle");

            migrationBuilder.DropColumn(
                name: "OpksPrivateEncrypted",
                table: "keyBundle");

            migrationBuilder.DropColumn(
                name: "OpksPublic",
                table: "keyBundle");

            migrationBuilder.CreateTable(
                name: "oneTimePreKeys",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PreKeyPublic = table.Column<byte[]>(type: "bytea", nullable: false),
                    PreKeyPrivateEncrypted = table.Column<byte[]>(type: "bytea", nullable: false),
                    Nonce = table.Column<byte[]>(type: "bytea", nullable: false),
                    Consumed = table.Column<bool>(type: "boolean", nullable: false),
                    ConsumedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_oneTimePreKeys", x => x.Id);
                    table.ForeignKey(
                        name: "FK_oneTimePreKeys_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_keyBundle_UserId",
                table: "keyBundle",
                column: "UserId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_oneTimePreKeys_UserId_Consumed",
                table: "oneTimePreKeys",
                columns: new[] { "UserId", "Consumed" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "oneTimePreKeys");

            migrationBuilder.DropIndex(
                name: "IX_keyBundle_UserId",
                table: "keyBundle");

            migrationBuilder.AddColumn<byte[]>(
                name: "OpksPrivateEncrypted",
                table: "keyBundle",
                type: "bytea",
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.AddColumn<byte[]>(
                name: "OpksPublic",
                table: "keyBundle",
                type: "bytea",
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_keyBundle_UserId",
                table: "keyBundle",
                column: "UserId");
        }
    }
}
