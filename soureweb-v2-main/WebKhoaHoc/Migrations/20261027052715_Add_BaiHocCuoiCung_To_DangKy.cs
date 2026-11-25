using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    /// <inheritdoc />
    public partial class Add_BaiHocCuoiCung_To_DangKy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BaiHocCuoiCungId",
                table: "DangKyKhoaHocs",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BaiHocCuoiCungId",
                table: "DangKyKhoaHocs");
        }
    }
}
