using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TPV.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTechnicianShiftsAndAbsences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TechnicianAbsences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    TechnicianId = table.Column<int>(type: "int", nullable: false),
                    StartsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Category = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TechnicianAbsences", x => x.Id);
                    table.CheckConstraint("CK_TechnicianAbsences_Category", "[Category] IN ('VACACIONES', 'INCAPACIDAD', 'CAPACITACION', 'OTRA')");
                    table.CheckConstraint("CK_TechnicianAbsences_PositiveInterval", "[EndsAt] > [StartsAt]");
                    table.ForeignKey(
                        name: "FK_TechnicianAbsences_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TechnicianAbsences_Technicians_TechnicianId",
                        column: x => x.TechnicianId,
                        principalTable: "Technicians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TechnicianShifts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    BranchId = table.Column<int>(type: "int", nullable: false),
                    TechnicianId = table.Column<int>(type: "int", nullable: false),
                    StartsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndsAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TechnicianShifts", x => x.Id);
                    table.CheckConstraint("CK_TechnicianShifts_PositiveInterval", "[EndsAt] > [StartsAt]");
                    table.ForeignKey(
                        name: "FK_TechnicianShifts_Branches_BranchId",
                        column: x => x.BranchId,
                        principalTable: "Branches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TechnicianShifts_Technicians_TechnicianId",
                        column: x => x.TechnicianId,
                        principalTable: "Technicians",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianAbsences_BranchId",
                table: "TechnicianAbsences",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianAbsences_TechnicianId",
                table: "TechnicianAbsences",
                column: "TechnicianId");

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianAbsences_TenantId_BranchId_StartsAt",
                table: "TechnicianAbsences",
                columns: new[] { "TenantId", "BranchId", "StartsAt" },
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianShifts_BranchId",
                table: "TechnicianShifts",
                column: "BranchId");

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianShifts_TechnicianId",
                table: "TechnicianShifts",
                column: "TechnicianId");

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianShifts_TenantId_BranchId_StartsAt",
                table: "TechnicianShifts",
                columns: new[] { "TenantId", "BranchId", "StartsAt" },
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_TechnicianShifts_TenantId_TechnicianId_StartsAt",
                table: "TechnicianShifts",
                columns: new[] { "TenantId", "TechnicianId", "StartsAt" },
                filter: "[IsActive] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TechnicianAbsences");

            migrationBuilder.DropTable(
                name: "TechnicianShifts");
        }
    }
}
