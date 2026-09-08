using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drivephile_API.Migrations
{
    /// <inheritdoc />
    public partial class newupdates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Add a temporary bytea column for the converted data
            migrationBuilder.AddColumn<byte[]>(
                name: "Nonce_temp",
                table: "fileMetadata",
                type: "bytea",
                nullable: true);

            // Convert existing text data to bytea using PostgreSQL's encoding function
            migrationBuilder.Sql(
                @"UPDATE ""fileMetadata"" SET ""Nonce_temp"" = encode(""Nonce""::bytea, 'escape')::bytea WHERE ""Nonce"" IS NOT NULL");

            // Drop the old text column
            migrationBuilder.DropColumn(
                name: "Nonce",
                table: "fileMetadata");

            // Rename the temporary column to the original name
            migrationBuilder.RenameColumn(
                name: "Nonce_temp",
                table: "fileMetadata",
                newName: "Nonce");

            // Set the column as NOT NULL
            migrationBuilder.AlterColumn<byte[]>(
                name: "Nonce",
                table: "fileMetadata",
                type: "bytea",
                nullable: false,
                oldClrType: typeof(byte[]),
                oldType: "bytea",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Nonce",
                table: "fileMetadata",
                type: "text",
                nullable: false,
                oldClrType: typeof(byte[]),
                oldType: "bytea");
        }
    }
}
