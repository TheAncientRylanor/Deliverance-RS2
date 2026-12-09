using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Deliverance.Services.Migrations
{
    /// <inheritdoc />
    public partial class AddDeviceTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DeviceTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DeviceTypes", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "DeviceTypes",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Computer" },
                    { 2, "Laptop" },
                    { 3, "Server" },
                    { 4, "Switch" },
                    { 5, "Router" },
                    { 6, "Projector" }
                });

            migrationBuilder.Sql(@"
                INSERT INTO DeviceTypes (Name)
                SELECT DISTINCT LEFT(LTRIM(RTRIM(d.Type)), 50)
                FROM Devices d
                WHERE NULLIF(LTRIM(RTRIM(d.Type)), '') IS NOT NULL
                    AND NOT EXISTS (
                        SELECT 1 FROM DeviceTypes t WHERE t.Name = LEFT(LTRIM(RTRIM(d.Type)), 50))");

            migrationBuilder.AddColumn<int>(
                name: "DeviceTypeId",
                table: "Devices",
                type: "int",
                nullable: true);

            migrationBuilder.Sql(@"
                UPDATE d SET d.DeviceTypeId = t.Id
                FROM Devices d
                INNER JOIN DeviceTypes t ON t.Name = LEFT(LTRIM(RTRIM(d.Type)), 50)");

            migrationBuilder.Sql("UPDATE Devices SET DeviceTypeId = 1 WHERE DeviceTypeId IS NULL");

            migrationBuilder.AlterColumn<int>(
                name: "DeviceTypeId",
                table: "Devices",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.DropColumn(
                name: "IconName",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Devices");

            migrationBuilder.CreateIndex(
                name: "IX_Devices_DeviceTypeId",
                table: "Devices",
                column: "DeviceTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_DeviceTypes_Name",
                table: "DeviceTypes",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Devices_DeviceTypes_DeviceTypeId",
                table: "Devices",
                column: "DeviceTypeId",
                principalTable: "DeviceTypes",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IconName",
                table: "Devices",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "Devices",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.Sql(@"
                UPDATE d SET d.Type = t.Name, d.IconName = LOWER(t.Name)
                FROM Devices d
                INNER JOIN DeviceTypes t ON t.Id = d.DeviceTypeId");

            migrationBuilder.DropForeignKey(
                name: "FK_Devices_DeviceTypes_DeviceTypeId",
                table: "Devices");

            migrationBuilder.DropIndex(
                name: "IX_Devices_DeviceTypeId",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "DeviceTypeId",
                table: "Devices");

            migrationBuilder.DropTable(
                name: "DeviceTypes");
        }
    }
}
