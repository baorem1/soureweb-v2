using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    /// <inheritdoc />
    public partial class AddLuatAI : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LuatAIs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenLuat = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PhamVi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    KichHoat = table.Column<bool>(type: "bit", nullable: false),
                    ThuTuUuTien = table.Column<int>(type: "int", nullable: false),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCapNhat = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiCapNhatId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LuatAIs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LuatAIs_AspNetUsers_NguoiCapNhatId",
                        column: x => x.NguoiCapNhatId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LuatAILichSus",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LuatAIId = table.Column<int>(type: "int", nullable: false),
                    TenLuat = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PhamVi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    KichHoat = table.Column<bool>(type: "bit", nullable: false),
                    ThuTuUuTien = table.Column<int>(type: "int", nullable: false),
                    HanhDong = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ThoiGian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NguoiThucHienId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LuatAILichSus", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LuatAILichSus_AspNetUsers_NguoiThucHienId",
                        column: x => x.NguoiThucHienId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LuatAILichSus_LuatAIs_LuatAIId",
                        column: x => x.LuatAIId,
                        principalTable: "LuatAIs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LuatAILichSus_LuatAIId",
                table: "LuatAILichSus",
                column: "LuatAIId");

            migrationBuilder.CreateIndex(
                name: "IX_LuatAILichSus_NguoiThucHienId",
                table: "LuatAILichSus",
                column: "NguoiThucHienId");

            migrationBuilder.CreateIndex(
                name: "IX_LuatAIs_NguoiCapNhatId",
                table: "LuatAIs",
                column: "NguoiCapNhatId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LuatAILichSus");

            migrationBuilder.DropTable(
                name: "LuatAIs");
        }
    }
}
