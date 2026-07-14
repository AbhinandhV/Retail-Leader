using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RetailLeader.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTaskExecutions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "TaskExecutions",
                columns: table => new
                {
                    TaskExecutionId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OfficeId = table.Column<string>(type: "TEXT", nullable: false),
                    ExecutionDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    TaskName = table.Column<string>(type: "TEXT", nullable: false),
                    LeaderMachineId = table.Column<Guid>(type: "TEXT", nullable: false),
                    LeadershipVersion = table.Column<long>(type: "INTEGER", nullable: false),
                    Status = table.Column<string>(type: "TEXT", nullable: false),
                    StartedUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    CompletedUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    ResultPayload = table.Column<string>(type: "TEXT", nullable: true),
                    ErrorMessage = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskExecutions", x => x.TaskExecutionId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TaskExecutions_LeaderMachineId",
                table: "TaskExecutions",
                column: "LeaderMachineId");

            migrationBuilder.CreateIndex(
                name: "IX_TaskExecutions_OfficeId_ExecutionDate",
                table: "TaskExecutions",
                columns: new[] { "OfficeId", "ExecutionDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TaskExecutions");
        }
    }
}
