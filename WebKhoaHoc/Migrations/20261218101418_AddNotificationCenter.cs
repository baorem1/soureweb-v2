using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationCenter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                @"IF COL_LENGTH(N'dbo.DangKyKhoaHocs', N'LastActivityAt') IS NULL
                  BEGIN
                      ALTER TABLE [dbo].[DangKyKhoaHocs]
                          ADD [LastActivityAt] datetime2 NOT NULL
                              CONSTRAINT [DF_DangKyKhoaHocs_LastActivityAt] DEFAULT (GETDATE());

                      EXEC(N'
                          UPDATE [DangKyKhoaHocs]
                          SET [LastActivityAt] = COALESCE(
                              (
                                  SELECT MAX([progress].[NgayHoanThanh])
                                  FROM [TienDoHocs] AS [progress]
                                  INNER JOIN [BaiHocs] AS [lesson] ON [progress].[BaiHocId] = [lesson].[Id]
                                  INNER JOIN [ChuongHocs] AS [section] ON [lesson].[ChuongHocId] = [section].[Id]
                                  WHERE [progress].[UserId] = [DangKyKhoaHocs].[UserId]
                                    AND [section].[KhoaHocId] = [DangKyKhoaHocs].[KhoaHocId]
                              ),
                              [NgayDangKy]);
                      ');
                  END;");

            migrationBuilder.CreateTable(
                name: "ThongBaos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Loai = table.Column<int>(type: "int", nullable: false),
                    TieuDe = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    NoiDung = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DuongDan = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    MaSuKien = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DoiTuongId = table.Column<int>(type: "int", nullable: true),
                    NgayTao = table.Column<DateTime>(type: "datetime2", nullable: false),
                    NgayDoc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBaos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThongBaos_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ThongBaos_UserId_MaSuKien",
                table: "ThongBaos",
                columns: new[] { "UserId", "MaSuKien" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ThongBaos");

            // This column may belong to a previously deployed reminder migration.
        }
    }
}
