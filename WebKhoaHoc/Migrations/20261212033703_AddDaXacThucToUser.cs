using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    /// <inheritdoc />
    public partial class AddDaXacThucToUser : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DaXacThuc",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DaXacThuc",
                table: "AspNetUsers");
        }
    }
}
