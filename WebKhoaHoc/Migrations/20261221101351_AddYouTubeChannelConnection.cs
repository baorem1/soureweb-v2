using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    /// <inheritdoc />
    public partial class AddYouTubeChannelConnection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "YouTubeChannelConnections",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    EncryptedRefreshToken = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ConnectedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YouTubeChannelConnections", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "YouTubeChannelConnections");
        }
    }
}
