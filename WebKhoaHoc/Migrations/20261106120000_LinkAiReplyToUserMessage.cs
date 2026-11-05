using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebKhoaHoc.Data;

namespace WebKhoaHoc.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261106120000_LinkAiReplyToUserMessage")]
    public partial class LinkAiReplyToUserMessage : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TraLoiChoTinNhanId",
                table: "TinNhans",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TinNhans_TraLoiChoTinNhanId",
                table: "TinNhans",
                column: "TraLoiChoTinNhanId");

            migrationBuilder.AddForeignKey(
                name: "FK_TinNhans_TinNhans_TraLoiChoTinNhanId",
                table: "TinNhans",
                column: "TraLoiChoTinNhanId",
                principalTable: "TinNhans",
                principalColumn: "Id",
                onDelete: ReferentialAction.NoAction);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TinNhans_TinNhans_TraLoiChoTinNhanId",
                table: "TinNhans");

            migrationBuilder.DropIndex(
                name: "IX_TinNhans_TraLoiChoTinNhanId",
                table: "TinNhans");

            migrationBuilder.DropColumn(
                name: "TraLoiChoTinNhanId",
                table: "TinNhans");
        }
    }
}
