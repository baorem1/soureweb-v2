using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    /// <inheritdoc />
    public partial class AddInvoiceInfo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChiTietDonHang_DonHangs_DonHangId",
                table: "ChiTietDonHang");

            migrationBuilder.DropForeignKey(
                name: "FK_ChiTietDonHang_KhoaHocs_KhoaHocId",
                table: "ChiTietDonHang");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ChiTietDonHang",
                table: "ChiTietDonHang");

            migrationBuilder.RenameTable(
                name: "ChiTietDonHang",
                newName: "ChiTietDonHangs");

            migrationBuilder.RenameIndex(
                name: "IX_ChiTietDonHang_KhoaHocId",
                table: "ChiTietDonHangs",
                newName: "IX_ChiTietDonHangs_KhoaHocId");

            migrationBuilder.RenameIndex(
                name: "IX_ChiTietDonHang_DonHangId",
                table: "ChiTietDonHangs",
                newName: "IX_ChiTietDonHangs_DonHangId");

            migrationBuilder.AddColumn<string>(
                name: "DiaChiXuatHoaDon",
                table: "DonHangs",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailNguoiNhan",
                table: "DonHangs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HoTenNguoiNhan",
                table: "DonHangs",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SoDienThoaiNguoiNhan",
                table: "DonHangs",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddPrimaryKey(
                name: "PK_ChiTietDonHangs",
                table: "ChiTietDonHangs",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ChiTietDonHangs_DonHangs_DonHangId",
                table: "ChiTietDonHangs",
                column: "DonHangId",
                principalTable: "DonHangs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ChiTietDonHangs_KhoaHocs_KhoaHocId",
                table: "ChiTietDonHangs",
                column: "KhoaHocId",
                principalTable: "KhoaHocs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ChiTietDonHangs_DonHangs_DonHangId",
                table: "ChiTietDonHangs");

            migrationBuilder.DropForeignKey(
                name: "FK_ChiTietDonHangs_KhoaHocs_KhoaHocId",
                table: "ChiTietDonHangs");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ChiTietDonHangs",
                table: "ChiTietDonHangs");

            migrationBuilder.DropColumn(
                name: "DiaChiXuatHoaDon",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "EmailNguoiNhan",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "HoTenNguoiNhan",
                table: "DonHangs");

            migrationBuilder.DropColumn(
                name: "SoDienThoaiNguoiNhan",
                table: "DonHangs");

            migrationBuilder.RenameTable(
                name: "ChiTietDonHangs",
                newName: "ChiTietDonHang");

            migrationBuilder.RenameIndex(
                name: "IX_ChiTietDonHangs_KhoaHocId",
                table: "ChiTietDonHang",
                newName: "IX_ChiTietDonHang_KhoaHocId");

            migrationBuilder.RenameIndex(
                name: "IX_ChiTietDonHangs_DonHangId",
                table: "ChiTietDonHang",
                newName: "IX_ChiTietDonHang_DonHangId");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ChiTietDonHang",
                table: "ChiTietDonHang",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_ChiTietDonHang_DonHangs_DonHangId",
                table: "ChiTietDonHang",
                column: "DonHangId",
                principalTable: "DonHangs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ChiTietDonHang_KhoaHocs_KhoaHocId",
                table: "ChiTietDonHang",
                column: "KhoaHocId",
                principalTable: "KhoaHocs",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
