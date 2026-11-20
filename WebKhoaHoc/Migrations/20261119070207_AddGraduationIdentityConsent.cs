using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    /// <inheritdoc />
    public partial class AddGraduationIdentityConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AnonymousMessage",
                table: "FacebookPagePosts",
                type: "nvarchar(max)",
                maxLength: 5000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "FacebookPagePosts",
                type: "nvarchar(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StudentUserId",
                table: "FacebookPagePosts",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DongYCongKhaiTotNghiep",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_FacebookPagePosts_StudentUserId_Status",
                table: "FacebookPagePosts",
                columns: new[] { "StudentUserId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FacebookPagePosts_StudentUserId_Status",
                table: "FacebookPagePosts");

            migrationBuilder.DropColumn(
                name: "AnonymousMessage",
                table: "FacebookPagePosts");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "FacebookPagePosts");

            migrationBuilder.DropColumn(
                name: "StudentUserId",
                table: "FacebookPagePosts");

            migrationBuilder.DropColumn(
                name: "DongYCongKhaiTotNghiep",
                table: "AspNetUsers");
        }
    }
}
