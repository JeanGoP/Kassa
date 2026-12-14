using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TPV.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkshopWorkSessionsAndCatalogDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Alias",
                table: "VehicleModels",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DisplacementCc",
                table: "VehicleModels",
                type: "decimal(9,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FuelSystem",
                table: "VehicleModels",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ModelYear",
                table: "VehicleModels",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TechnicianId",
                table: "ServiceOrderWorks",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TechnicianId",
                table: "ServiceOrders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CostCenter",
                table: "Branches",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WorkshopType",
                table: "Branches",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ServiceOrderWorkSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServiceOrderWorkId = table.Column<int>(type: "int", nullable: false),
                    TechnicianId = table.Column<int>(type: "int", nullable: false),
                    TechnicianName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    StartedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    EndedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    PauseReason = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceOrderWorkSessions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceOrderWorkSessions_ServiceOrderWorks_ServiceOrderWorkId",
                        column: x => x.ServiceOrderWorkId,
                        principalTable: "ServiceOrderWorks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOrderWorkSessions_ActiveWork",
                table: "ServiceOrderWorkSessions",
                column: "ServiceOrderWorkId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceOrderWorkSessions_ServiceOrderWorkId_StartedAt",
                table: "ServiceOrderWorkSessions",
                columns: new[] { "ServiceOrderWorkId", "StartedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ServiceOrderWorkSessions");

            migrationBuilder.DropColumn(
                name: "Alias",
                table: "VehicleModels");

            migrationBuilder.DropColumn(
                name: "DisplacementCc",
                table: "VehicleModels");

            migrationBuilder.DropColumn(
                name: "FuelSystem",
                table: "VehicleModels");

            migrationBuilder.DropColumn(
                name: "ModelYear",
                table: "VehicleModels");

            migrationBuilder.DropColumn(
                name: "TechnicianId",
                table: "ServiceOrderWorks");

            migrationBuilder.DropColumn(
                name: "TechnicianId",
                table: "ServiceOrders");

            migrationBuilder.DropColumn(
                name: "CostCenter",
                table: "Branches");

            migrationBuilder.DropColumn(
                name: "WorkshopType",
                table: "Branches");
        }
    }
}
