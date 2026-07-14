using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RetailLeader.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddMachinesAndLeadership : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Products");

            migrationBuilder.CreateTable(
                name: "Leaderships",
                columns: table => new
                {
                    OfficeId = table.Column<string>(type: "TEXT", nullable: false),
                    LeaderMachineId = table.Column<Guid>(type: "TEXT", nullable: true),
                    LeaseExpiryUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Version = table.Column<long>(type: "INTEGER", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Leaderships", x => x.OfficeId);
                });

            migrationBuilder.CreateTable(
                name: "Machines",
                columns: table => new
                {
                    MachineId = table.Column<Guid>(type: "TEXT", nullable: false),
                    MachineName = table.Column<string>(type: "TEXT", nullable: false),
                    OfficeId = table.Column<string>(type: "TEXT", nullable: false),
                    MachineType = table.Column<string>(type: "TEXT", nullable: false),
                    IsEligible = table.Column<bool>(type: "INTEGER", nullable: false),
                    LastHeartbeatUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    UpdatedUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Machines", x => x.MachineId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Leaderships_LeaderMachineId",
                table: "Leaderships",
                column: "LeaderMachineId");

            migrationBuilder.CreateIndex(
                name: "IX_Machines_OfficeId",
                table: "Machines",
                column: "OfficeId");

            migrationBuilder.CreateIndex(
                name: "IX_Machines_OfficeId_MachineName",
                table: "Machines",
                columns: new[] { "OfficeId", "MachineName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Leaderships");

            migrationBuilder.DropTable(
                name: "Machines");

            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Description = table.Column<string>(type: "TEXT", nullable: true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Price = table.Column<decimal>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                });
        }
    }
}
