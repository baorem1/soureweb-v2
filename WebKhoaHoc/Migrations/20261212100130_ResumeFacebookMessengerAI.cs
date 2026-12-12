using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    /// <inheritdoc />
    public partial class ResumeFacebookMessengerAI : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                UPDATE [CauHinhKenhs]
                SET [BatAI] = 1
                WHERE [Kenh] = 1;

                UPDATE [HoiThoais]
                SET [AIDangBat] = 1,
                    [TrangThai] = 0,
                    [ThoiGianCapNhat] = GETDATE()
                WHERE [Kenh] = 1
                  AND [TrangThai] <> 2;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
