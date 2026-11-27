using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AITrainersHub.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddJobsAndAnalyticsTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "JobBoardIdentifier",
                table: "Platforms",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "JobBoardProvider",
                table: "Platforms",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastJobsSyncedAt",
                table: "Platforms",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DailySiteStats",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    UniqueVisitorsCount = table.Column<int>(type: "int", nullable: false),
                    TotalPageViews = table.Column<int>(type: "int", nullable: false),
                    TotalJobApplyClicks = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DailySiteStats", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Jobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PlatformId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CategoryId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TitleEn = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    TitleAr = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    SummaryEn = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    SummaryAr = table.Column<string>(type: "nvarchar(600)", maxLength: 600, nullable: true),
                    DescriptionEn = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DescriptionAr = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Location = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ApplyUrl = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    PayRange = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MaxHourlyRate = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: true),
                    RequiredSkills = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SupportedLanguages = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    RequiresExperience = table.Column<bool>(type: "bit", nullable: false),
                    PostedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExternalJobId = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SourceProvider = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    LastSyncedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ViewsCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ApplyClicksCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Jobs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Jobs_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Jobs_Platforms_PlatformId",
                        column: x => x.PlatformId,
                        principalTable: "Platforms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "VisitorActivityLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VisitorHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    EventType = table.Column<byte>(type: "tinyint", nullable: false),
                    JobId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    PlatformId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VisitorActivityLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VisitorActivityLogs_Jobs_JobId",
                        column: x => x.JobId,
                        principalTable: "Jobs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_VisitorActivityLogs_Platforms_PlatformId",
                        column: x => x.PlatformId,
                        principalTable: "Platforms",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_DailySiteStats_Date",
                table: "DailySiteStats",
                column: "Date",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_CategoryId_IsActive",
                table: "Jobs",
                columns: new[] { "CategoryId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_IsActive_PostedAt",
                table: "Jobs",
                columns: new[] { "IsActive", "PostedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_PlatformId_ExternalJobId",
                table: "Jobs",
                columns: new[] { "PlatformId", "ExternalJobId" },
                unique: true,
                filter: "[ExternalJobId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_PlatformId_IsActive",
                table: "Jobs",
                columns: new[] { "PlatformId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Jobs_RequiresExperience_IsActive",
                table: "Jobs",
                columns: new[] { "RequiresExperience", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_VisitorActivityLogs_JobId_EventType_CreatedAt",
                table: "VisitorActivityLogs",
                columns: new[] { "JobId", "EventType", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_VisitorActivityLogs_PlatformId",
                table: "VisitorActivityLogs",
                column: "PlatformId");

            migrationBuilder.CreateIndex(
                name: "IX_VisitorActivityLogs_VisitorHash_EventType_CreatedAt",
                table: "VisitorActivityLogs",
                columns: new[] { "VisitorHash", "EventType", "CreatedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DailySiteStats");

            migrationBuilder.DropTable(
                name: "VisitorActivityLogs");

            migrationBuilder.DropTable(
                name: "Jobs");

            migrationBuilder.DropColumn(
                name: "JobBoardIdentifier",
                table: "Platforms");

            migrationBuilder.DropColumn(
                name: "JobBoardProvider",
                table: "Platforms");

            migrationBuilder.DropColumn(
                name: "LastJobsSyncedAt",
                table: "Platforms");
        }
    }
}
