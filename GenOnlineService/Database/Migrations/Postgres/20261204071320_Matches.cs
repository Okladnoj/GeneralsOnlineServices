using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GenOnlineService.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class Matches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "match_history");

            migrationBuilder.CreateTable(
                name: "match_id_workers",
                columns: table => new
                {
                    worker_id = table.Column<int>(type: "integer", nullable: false),
                    holder = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    generation = table.Column<long>(type: "bigint", nullable: false),
                    reserved_until = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_match_id_workers", x => x.worker_id);
                });

            migrationBuilder.InsertData(
                table: "match_id_workers",
                columns: new[] { "worker_id", "generation", "holder", "reserved_until" },
                values: new object[,]
                {
                    { 0, 0L, "", 0L },
                    { 1, 0L, "", 0L },
                    { 2, 0L, "", 0L },
                    { 3, 0L, "", 0L },
                    { 4, 0L, "", 0L },
                    { 5, 0L, "", 0L },
                    { 6, 0L, "", 0L },
                    { 7, 0L, "", 0L },
                    { 8, 0L, "", 0L },
                    { 9, 0L, "", 0L },
                    { 10, 0L, "", 0L },
                    { 11, 0L, "", 0L },
                    { 12, 0L, "", 0L },
                    { 13, 0L, "", 0L },
                    { 14, 0L, "", 0L },
                    { 15, 0L, "", 0L },
                    { 16, 0L, "", 0L },
                    { 17, 0L, "", 0L },
                    { 18, 0L, "", 0L },
                    { 19, 0L, "", 0L },
                    { 20, 0L, "", 0L },
                    { 21, 0L, "", 0L },
                    { 22, 0L, "", 0L },
                    { 23, 0L, "", 0L },
                    { 24, 0L, "", 0L },
                    { 25, 0L, "", 0L },
                    { 26, 0L, "", 0L },
                    { 27, 0L, "", 0L },
                    { 28, 0L, "", 0L },
                    { 29, 0L, "", 0L },
                    { 30, 0L, "", 0L },
                    { 31, 0L, "", 0L }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "match_id_workers");

            migrationBuilder.CreateTable(
                name: "match_history",
                columns: table => new
                {
                    match_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    allow_observers = table.Column<bool>(type: "boolean", nullable: false),
                    exe_crc = table.Column<long>(type: "bigint", nullable: false),
                    finished = table.Column<bool>(type: "boolean", nullable: false),
                    ini_crc = table.Column<long>(type: "bigint", nullable: false),
                    limit_superweapons = table.Column<bool>(type: "boolean", nullable: false),
                    lobby_type = table.Column<byte>(type: "smallint", nullable: true),
                    map_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    map_official = table.Column<bool>(type: "boolean", nullable: false),
                    map_path = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    match_roster_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: ""),
                    max_cam_height = table.Column<int>(type: "integer", nullable: false),
                    member_slot_0 = table.Column<string>(type: "text", nullable: true),
                    member_slot_1 = table.Column<string>(type: "text", nullable: true),
                    member_slot_2 = table.Column<string>(type: "text", nullable: true),
                    member_slot_3 = table.Column<string>(type: "text", nullable: true),
                    member_slot_4 = table.Column<string>(type: "text", nullable: true),
                    member_slot_5 = table.Column<string>(type: "text", nullable: true),
                    member_slot_6 = table.Column<string>(type: "text", nullable: true),
                    member_slot_7 = table.Column<string>(type: "text", nullable: true),
                    name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    owner = table.Column<long>(type: "bigint", nullable: false),
                    started = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    starting_cash = table.Column<long>(type: "bigint", nullable: false),
                    time_finished = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    track_stats = table.Column<bool>(type: "boolean", nullable: false),
                    vanilla_teams = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_match_history", x => x.match_id);
                });
        }
    }
}
