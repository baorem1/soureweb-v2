using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebKhoaHoc.Data;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261222133000_AddBroadcastNotificationAttachments")]
    public partial class AddBroadcastNotificationAttachments : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ThongBaoTepDinhKems",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ThongBaoId = table.Column<int>(type: "int", nullable: false),
                    TenGoc = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    TenLuu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    KichThuoc = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBaoTepDinhKems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThongBaoTepDinhKems_ThongBaos_ThongBaoId",
                        column: x => x.ThongBaoId,
                        principalTable: "ThongBaos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaoTepDinhKems_ThongBaoId",
                table: "ThongBaoTepDinhKems",
                column: "ThongBaoId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ThongBaoTepDinhKems");
        }
    }
}
