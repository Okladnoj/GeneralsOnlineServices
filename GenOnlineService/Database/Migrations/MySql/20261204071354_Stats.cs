using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenOnlineService.Migrations.MySql
{
    /// <inheritdoc />
    public partial class Stats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_stats_v2");

            migrationBuilder.CreateTable(
                name: "player_game_stats",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    game = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    games_as_random = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    last_general = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    games_in_row_with_last_general = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    challenge_medals = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    battle_honors = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    qm_wins_in_a_row = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    max_qm_wins_in_a_row = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    wins_in_a_row = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    max_wins_in_a_row = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    losses_in_a_row = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    max_losses_in_a_row = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    discons_in_a_row = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    max_discons_in_a_row = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    desyncs_in_a_row = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    max_desyncs_in_a_row = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    built_particle_cannon = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    built_nuke = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    built_scud = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_game_stats", x => new { x.user_id, x.game });
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "player_general_stats",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    game = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    general = table.Column<short>(type: "smallint", nullable: false),
                    wins = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    losses = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    games = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    duration = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    units_killed = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    units_lost = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    units_built = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    buildings_killed = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    buildings_lost = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    buildings_built = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    earnings = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    tech_captured = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    disconnects = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    desyncs = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    surrenders = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    games_of_2p = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    games_of_3p = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    games_of_4p = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    games_of_5p = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    games_of_6p = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    games_of_7p = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    games_of_8p = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    custom_games = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    quick_matches = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_general_stats", x => new { x.user_id, x.game, x.general });
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "player_stats",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    stats = table.Column<string>(type: "json", nullable: false),
                    updated_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_stats", x => x.user_id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "player_game_stats");

            migrationBuilder.DropTable(
                name: "player_general_stats");

            migrationBuilder.DropTable(
                name: "player_stats");

            migrationBuilder.CreateTable(
                name: "user_stats_v2",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    stats = table.Column<string>(type: "longtext", nullable: false, collation: "utf8mb4_bin")
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_stats_v2", x => x.user_id);
                    table.CheckConstraint("CK_user_stats_v2_stats_json_valid", "json_valid(`stats`)");
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }
    }
}
