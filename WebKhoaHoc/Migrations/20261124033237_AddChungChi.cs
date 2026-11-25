using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    /// <inheritdoc />
    public partial class AddChungChi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChungChis",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaChungChi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    KhoaHocId = table.Column<int>(type: "int", nullable: false),
                    TenHocVien = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    TenKhoaHoc = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    NgayHoanThanh = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayCap = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TrangThai = table.Column<int>(type: "int", nullable: false),
                    LyDoThuHoi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    NgayThuHoi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChungChis", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChungChis_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ChungChis_KhoaHocs_KhoaHocId",
                        column: x => x.KhoaHocId,
                        principalTable: "KhoaHocs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChungChis_KhoaHocId",
                table: "ChungChis",
                column: "KhoaHocId");

            migrationBuilder.CreateIndex(
                name: "IX_ChungChis_MaChungChi",
                table: "ChungChis",
                column: "MaChungChi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChungChis_UserId_KhoaHocId",
                table: "ChungChis",
                columns: new[] { "UserId", "KhoaHocId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChungChis");
        }
    }
}
