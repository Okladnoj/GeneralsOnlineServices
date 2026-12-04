using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenOnlineService.Migrations.MySql
{
    /// <inheritdoc />
    public partial class Failover : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "leaderboard_daily");

            migrationBuilder.DropTable(
                name: "leaderboard_monthly");

            migrationBuilder.DropTable(
                name: "leaderboard_yearly");

            migrationBuilder.CreateTable(
                name: "realtime_lease",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false),
                    holder = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    epoch = table.Column<long>(type: "bigint", nullable: false),
                    expires_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    standby = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    standby_expires_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    standby_started_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    handover_requested_at = table.Column<DateTime>(type: "datetime(6)", nullable: true),
                    handover_target = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    handover_confirmed_at = table.Column<DateTime>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_realtime_lease", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "realtime_lease",
                columns: new[] { "id", "epoch", "expires_at", "handover_confirmed_at", "handover_requested_at", "handover_target", "holder", "standby", "standby_expires_at", "standby_started_at" },
                values: new object[] { 1, 0L, new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), null, null, null, "", null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "realtime_lease");

            migrationBuilder.CreateTable(
                name: "leaderboard_daily",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    day_of_year = table.Column<int>(type: "int", nullable: false),
                    year = table.Column<int>(type: "int", nullable: false),
                    losses = table.Column<int>(type: "int", nullable: true),
                    points = table.Column<int>(type: "int", nullable: true),
                    wins = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leaderboard_daily", x => new { x.user_id, x.day_of_year, x.year });
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "leaderboard_monthly",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    month_of_year = table.Column<int>(type: "int", nullable: false),
                    year = table.Column<int>(type: "int", nullable: false),
                    losses = table.Column<int>(type: "int", nullable: true),
                    points = table.Column<int>(type: "int", nullable: true),
                    wins = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leaderboard_monthly", x => new { x.user_id, x.month_of_year, x.year });
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "leaderboard_yearly",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    year = table.Column<int>(type: "int", nullable: false),
                    losses = table.Column<int>(type: "int", nullable: true),
                    points = table.Column<int>(type: "int", nullable: true),
                    wins = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leaderboard_yearly", x => new { x.user_id, x.year });
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }
    }
}
