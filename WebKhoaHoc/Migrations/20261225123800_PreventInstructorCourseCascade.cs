using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebKhoaHoc.Data;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261225123800_PreventInstructorCourseCascade")]
    public partial class PreventInstructorCourseCascade : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KhoaHocs_GiangViens_GiangVienId",
                table: "KhoaHocs");

            migrationBuilder.AddForeignKey(
                name: "FK_KhoaHocs_GiangViens_GiangVienId",
                table: "KhoaHocs",
                column: "GiangVienId",
                principalTable: "GiangViens",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_KhoaHocs_GiangViens_GiangVienId",
                table: "KhoaHocs");

            migrationBuilder.AddForeignKey(
                name: "FK_KhoaHocs_GiangViens_GiangVienId",
                table: "KhoaHocs",
                column: "GiangVienId",
                principalTable: "GiangViens",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
