using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Deliverance.Services.Migrations
{
    /// <inheritdoc />
    public partial class AddReportOutcomesAndHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DateSeen",
                table: "Reports",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Outcome",
                table: "Reports",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReportSeenBy",
                table: "Reports",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Outcome",
                table: "DeviceReports",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "OutcomeAt",
                table: "DeviceReports",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OutcomeByUserUUID",
                table: "DeviceReports",
                type: "UNIQUEIDENTIFIER",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OutcomeReason",
                table: "DeviceReports",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ReportStatusChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReportId = table.Column<int>(type: "int", nullable: false),
                    FromStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    ToStatus = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DeviceId = table.Column<int>(type: "int", nullable: true),
                    Outcome = table.Column<int>(type: "int", nullable: true),
                    ChangedByUserUUID = table.Column<Guid>(type: "UNIQUEIDENTIFIER", nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReportStatusChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ReportStatusChanges_Devices_DeviceId",
                        column: x => x.DeviceId,
                        principalTable: "Devices",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ReportStatusChanges_Reports_ReportId",
                        column: x => x.ReportId,
                        principalTable: "Reports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ReportStatusChanges_Users_ChangedByUserUUID",
                        column: x => x.ChangedByUserUUID,
                        principalTable: "Users",
                        principalColumn: "UUID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_DeviceReports_OutcomeByUserUUID",
                table: "DeviceReports",
                column: "OutcomeByUserUUID");

            migrationBuilder.CreateIndex(
                name: "IX_ReportStatusChanges_ChangedByUserUUID",
                table: "ReportStatusChanges",
                column: "ChangedByUserUUID");

            migrationBuilder.CreateIndex(
                name: "IX_ReportStatusChanges_DeviceId",
                table: "ReportStatusChanges",
                column: "DeviceId");

            migrationBuilder.CreateIndex(
                name: "IX_ReportStatusChanges_ReportId_ChangedAt",
                table: "ReportStatusChanges",
                columns: new[] { "ReportId", "ChangedAt" });

            migrationBuilder.AddForeignKey(
                name: "FK_DeviceReports_Users_OutcomeByUserUUID",
                table: "DeviceReports",
                column: "OutcomeByUserUUID",
                principalTable: "Users",
                principalColumn: "UUID");

            migrationBuilder.Sql(@"
UPDATE [Reports]
SET [Outcome] = CASE WHEN [Comment] LIKE N'False alarm%' THEN 2 ELSE 1 END
WHERE [Status] = N'ClearedReportState';");

            migrationBuilder.Sql(@"
UPDATE dr
SET dr.[Outcome] = r.[Outcome],
    dr.[OutcomeReason] = r.[Comment],
    dr.[OutcomeAt] = r.[DateCleared],
    dr.[OutcomeByUserUUID] = (SELECT TOP 1 u.[UUID] FROM [Users] u WHERE u.[Username] = r.[ReportClearedBy])
FROM [DeviceReports] dr
JOIN [OfficeReports] o ON o.[Id] = dr.[OfficeReportId]
JOIN [Reports] r ON r.[Id] = o.[ReportId]
WHERE r.[Status] = N'ClearedReportState';");

            migrationBuilder.Sql(@"
INSERT INTO [ReportStatusChanges] ([ReportId], [FromStatus], [ToStatus], [ChangedByUserUUID], [ChangedAt])
SELECT [Id], NULL,
       CASE WHEN [Status] = N'DraftReportState' THEN N'DraftReportState' ELSE N'UnseenReportState' END,
       [UserUUID], [DateReported]
FROM [Reports];");

            migrationBuilder.Sql(@"
INSERT INTO [ReportStatusChanges] ([ReportId], [FromStatus], [ToStatus], [Outcome], [ChangedByUserUUID], [ChangedAt], [Reason])
SELECT r.[Id], N'SeenReportState', N'ClearedReportState', r.[Outcome], a.[UUID], r.[DateCleared], r.[Comment]
FROM [Reports] r
CROSS APPLY (SELECT TOP 1 u.[UUID] FROM [Users] u WHERE u.[Username] = r.[ReportClearedBy]) a
WHERE r.[Status] = N'ClearedReportState' AND r.[DateCleared] IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DeviceReports_Users_OutcomeByUserUUID",
                table: "DeviceReports");

            migrationBuilder.DropTable(
                name: "ReportStatusChanges");

            migrationBuilder.DropIndex(
                name: "IX_DeviceReports_OutcomeByUserUUID",
                table: "DeviceReports");

            migrationBuilder.DropColumn(
                name: "DateSeen",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "Outcome",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "ReportSeenBy",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "Outcome",
                table: "DeviceReports");

            migrationBuilder.DropColumn(
                name: "OutcomeAt",
                table: "DeviceReports");

            migrationBuilder.DropColumn(
                name: "OutcomeByUserUUID",
                table: "DeviceReports");

            migrationBuilder.DropColumn(
                name: "OutcomeReason",
                table: "DeviceReports");
        }
    }
}
