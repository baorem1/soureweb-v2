using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    /// <inheritdoc />
    public partial class AddLearningProgressUniqueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TienDoHocs_UserId",
                table: "TienDoHocs");

            migrationBuilder.DropIndex(
                name: "IX_DangKyKhoaHocs_UserId",
                table: "DangKyKhoaHocs");

            migrationBuilder.CreateIndex(
                name: "IX_TienDoHocs_UserId_BaiHocId",
                table: "TienDoHocs",
                columns: new[] { "UserId", "BaiHocId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DangKyKhoaHocs_UserId_KhoaHocId",
                table: "DangKyKhoaHocs",
                columns: new[] { "UserId", "KhoaHocId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_TienDoHocs_UserId_BaiHocId",
                table: "TienDoHocs");

            migrationBuilder.DropIndex(
                name: "IX_DangKyKhoaHocs_UserId_KhoaHocId",
                table: "DangKyKhoaHocs");

            migrationBuilder.CreateIndex(
                name: "IX_TienDoHocs_UserId",
                table: "TienDoHocs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_DangKyKhoaHocs_UserId",
                table: "DangKyKhoaHocs",
                column: "UserId");
        }
    }
}
