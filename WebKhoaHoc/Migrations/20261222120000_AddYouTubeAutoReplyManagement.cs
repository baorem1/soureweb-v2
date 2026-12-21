using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using WebKhoaHoc.Data;

#nullable disable

namespace WebKhoaHoc.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20261222120000_AddYouTubeAutoReplyManagement")]
    public partial class AddYouTubeAutoReplyManagement : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ChannelId",
                table: "YouTubeChannelConnections",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "ChannelTitle",
                table: "YouTubeChannelConnections",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "UploadsPlaylistId",
                table: "YouTubeChannelConnections",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "AutoReplyEnabled",
                table: "YouTubeChannelConnections",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "AutoReplyStartedAtUtc",
                table: "YouTubeChannelConnections",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "YouTubeAutoReplyLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CommentId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    VideoId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    GeneratedReply = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(1500)", maxLength: 1500, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CommentPublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AttemptedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YouTubeAutoReplyLogs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_YouTubeAutoReplyLogs_CommentId",
                table: "YouTubeAutoReplyLogs",
                column: "CommentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_YouTubeAutoReplyLogs_AttemptedAtUtc",
                table: "YouTubeAutoReplyLogs",
                column: "AttemptedAtUtc");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "YouTubeAutoReplyLogs");

            migrationBuilder.DropColumn(name: "AutoReplyEnabled", table: "YouTubeChannelConnections");
            migrationBuilder.DropColumn(name: "AutoReplyStartedAtUtc", table: "YouTubeChannelConnections");
            migrationBuilder.DropColumn(name: "ChannelId", table: "YouTubeChannelConnections");
            migrationBuilder.DropColumn(name: "ChannelTitle", table: "YouTubeChannelConnections");
            migrationBuilder.DropColumn(name: "UploadsPlaylistId", table: "YouTubeChannelConnections");
        }
    }
}
