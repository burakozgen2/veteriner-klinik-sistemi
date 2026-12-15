using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinikSistemi.Migrations
{
    /// <inheritdoc />
    public partial class AddMcpApiKeyToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "McpApiKey",
                table: "AspNetUsers",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_McpApiKey",
                table: "AspNetUsers",
                column: "McpApiKey",
                unique: true,
                filter: "[McpApiKey] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_McpApiKey",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "McpApiKey",
                table: "AspNetUsers");
        }
    }
}
