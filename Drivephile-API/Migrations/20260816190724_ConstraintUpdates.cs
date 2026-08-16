using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Drivephile_API.Migrations
{
    /// <inheritdoc />
    public partial class ConstraintUpdates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_KeyBundle_IkPriv_NotEmpty",
                table: "keyBundle");

            migrationBuilder.DropCheckConstraint(
                name: "CK_KeyBundle_Nonce_Length",
                table: "keyBundle");

            migrationBuilder.DropCheckConstraint(
                name: "CK_KeyBundle_Salt_Length",
                table: "keyBundle");

            migrationBuilder.DropCheckConstraint(
                name: "CK_KeyBundle_SpkPriv_NotEmpty",
                table: "keyBundle");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_KeyBundle_IkPriv_NotEmpty",
                table: "keyBundle",
                sql: "length(\"IkPrivateKeyEncrypted\") > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_KeyBundle_Nonce_Length",
                table: "keyBundle",
                sql: "length(\"Nonce\") = 24");

            migrationBuilder.AddCheckConstraint(
                name: "CK_KeyBundle_Salt_Length",
                table: "keyBundle",
                sql: "length(\"Salt\") >= 16");

            migrationBuilder.AddCheckConstraint(
                name: "CK_KeyBundle_SpkPriv_NotEmpty",
                table: "keyBundle",
                sql: "length(\"SpkPrivateKeyEncrypted\") > 0");
        }
    }
}
