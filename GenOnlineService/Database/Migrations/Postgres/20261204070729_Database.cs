using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GenOnlineService.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class Database : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ac_reviews_crc",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    original_crc = table.Column<string>(type: "varchar(64)", nullable: false),
                    diff_crc = table.Column<string>(type: "varchar(64)", nullable: false),
                    most_recent_match = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ac_reviews_crc", x => new { x.user_id, x.original_crc, x.diff_crc, x.most_recent_match });
                });

            migrationBuilder.CreateTable(
                name: "ac_reviews_modules",
                columns: table => new
                {
                    report_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    match_id = table.Column<long>(type: "bigint", nullable: false),
                    module_name = table.Column<string>(type: "varchar(128)", nullable: false),
                    module_path = table.Column<string>(type: "varchar(512)", nullable: false),
                    module_size = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ac_reviews_modules", x => x.report_id);
                });

            migrationBuilder.CreateTable(
                name: "ac_reviews_new_account_games",
                columns: table => new
                {
                    report_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    match_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ac_reviews_new_account_games", x => x.report_id);
                });

            migrationBuilder.CreateTable(
                name: "ac_reviews_probes",
                columns: table => new
                {
                    report_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    match_id = table.Column<long>(type: "bigint", nullable: false),
                    reason = table.Column<string>(type: "varchar(256)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ac_reviews_probes", x => x.report_id);
                });

            migrationBuilder.CreateTable(
                name: "blocks",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    blocked_user_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_blocks", x => new { x.user_id, x.blocked_user_id });
                });

            migrationBuilder.CreateTable(
                name: "connection_outcomes",
                columns: table => new
                {
                    day_of_year = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ipv4_count = table.Column<int>(type: "integer", nullable: true),
                    ipv6_count = table.Column<int>(type: "integer", nullable: true),
                    success_count = table.Column<int>(type: "integer", nullable: true),
                    failed_count = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_connection_outcomes", x => x.day_of_year);
                });

            migrationBuilder.CreateTable(
                name: "daily_stats",
                columns: table => new
                {
                    day_of_year = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    stats_structure = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_daily_stats", x => x.day_of_year);
                });

            migrationBuilder.CreateTable(
                name: "devices",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    value_hmac = table.Column<byte[]>(type: "bytea", fixedLength: true, maxLength: 32, nullable: false),
                    value_raw = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    first_seen_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_devices", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "friend_requests",
                columns: table => new
                {
                    from_user_id = table.Column<long>(type: "bigint", nullable: false),
                    to_user_id = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_friend_requests", x => new { x.from_user_id, x.to_user_id });
                });

            migrationBuilder.CreateTable(
                name: "friends",
                columns: table => new
                {
                    user_id_1 = table.Column<long>(type: "bigint", nullable: false),
                    user_id_2 = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_friends", x => new { x.user_id_1, x.user_id_2 });
                });

            migrationBuilder.CreateTable(
                name: "friendships",
                columns: table => new
                {
                    user_id_low = table.Column<long>(type: "bigint", nullable: false),
                    user_id_high = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_friendships", x => new { x.user_id_low, x.user_id_high });
                });

            migrationBuilder.CreateTable(
                name: "identities",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    provider = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    extern_uid = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_used_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_identities", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "leaderboard_daily",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    day_of_year = table.Column<int>(type: "integer", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    points = table.Column<int>(type: "integer", nullable: true),
                    wins = table.Column<int>(type: "integer", nullable: true),
                    losses = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leaderboard_daily", x => new { x.user_id, x.day_of_year, x.year });
                });

            migrationBuilder.CreateTable(
                name: "leaderboard_entries",
                columns: table => new
                {
                    game = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false, defaultValue: "zerohour"),
                    period = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    points = table.Column<int>(type: "integer", nullable: false),
                    wins = table.Column<int>(type: "integer", nullable: false),
                    losses = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leaderboard_entries", x => new { x.game, x.period, x.period_start, x.user_id });
                });

            migrationBuilder.CreateTable(
                name: "leaderboard_monthly",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    month_of_year = table.Column<int>(type: "integer", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    points = table.Column<int>(type: "integer", nullable: true),
                    wins = table.Column<int>(type: "integer", nullable: true),
                    losses = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leaderboard_monthly", x => new { x.user_id, x.month_of_year, x.year });
                });

            migrationBuilder.CreateTable(
                name: "leaderboard_yearly",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    points = table.Column<int>(type: "integer", nullable: true),
                    wins = table.Column<int>(type: "integer", nullable: true),
                    losses = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leaderboard_yearly", x => new { x.user_id, x.year });
                });

            migrationBuilder.CreateTable(
                name: "match_history",
                columns: table => new
                {
                    match_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    owner = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    finished = table.Column<bool>(type: "boolean", nullable: false),
                    started = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    time_finished = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    map_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    map_official = table.Column<bool>(type: "boolean", nullable: false),
                    match_roster_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: ""),
                    lobby_type = table.Column<byte>(type: "smallint", nullable: true),
                    vanilla_teams = table.Column<bool>(type: "boolean", nullable: false),
                    starting_cash = table.Column<long>(type: "bigint", nullable: false),
                    limit_superweapons = table.Column<bool>(type: "boolean", nullable: false),
                    track_stats = table.Column<bool>(type: "boolean", nullable: false),
                    allow_observers = table.Column<bool>(type: "boolean", nullable: false),
                    max_cam_height = table.Column<int>(type: "integer", nullable: false),
                    exe_crc = table.Column<long>(type: "bigint", nullable: false),
                    ini_crc = table.Column<long>(type: "bigint", nullable: false),
                    map_path = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    member_slot_0 = table.Column<string>(type: "text", nullable: true),
                    member_slot_1 = table.Column<string>(type: "text", nullable: true),
                    member_slot_2 = table.Column<string>(type: "text", nullable: true),
                    member_slot_3 = table.Column<string>(type: "text", nullable: true),
                    member_slot_4 = table.Column<string>(type: "text", nullable: true),
                    member_slot_5 = table.Column<string>(type: "text", nullable: true),
                    member_slot_6 = table.Column<string>(type: "text", nullable: true),
                    member_slot_7 = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_match_history", x => x.match_id);
                });

            migrationBuilder.CreateTable(
                name: "matches",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    owner_user_id = table.Column<long>(type: "bigint", nullable: true),
                    name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    lobby_type = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    roster_type = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    map_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    map_path = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    is_official_map = table.Column<bool>(type: "boolean", nullable: false),
                    vanilla_teams = table.Column<bool>(type: "boolean", nullable: false),
                    starting_cash = table.Column<long>(type: "bigint", nullable: false),
                    limit_superweapons = table.Column<bool>(type: "boolean", nullable: false),
                    track_stats = table.Column<bool>(type: "boolean", nullable: false),
                    allow_observers = table.Column<bool>(type: "boolean", nullable: false),
                    max_cam_height = table.Column<int>(type: "integer", nullable: false),
                    game = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    exe_crc = table.Column<long>(type: "bigint", nullable: false),
                    ini_crc = table.Column<long>(type: "bigint", nullable: false),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    finished_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    team_size = table.Column<short>(type: "smallint", nullable: true),
                    desynced = table.Column<bool>(type: "boolean", nullable: false),
                    has_ai = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_matches", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "player_network",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    relay_region = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    port_mapping = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    ipv4 = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true),
                    ipv6 = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_network", x => x.user_id);
                });

            migrationBuilder.CreateTable(
                name: "player_preferences",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    color = table.Column<int>(type: "integer", nullable: true),
                    side = table.Column<int>(type: "integer", nullable: true),
                    map = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    starting_money = table.Column<int>(type: "integer", nullable: true),
                    limit_superweapons = table.Column<bool>(type: "boolean", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_preferences", x => x.user_id);
                });

            migrationBuilder.CreateTable(
                name: "player_ratings",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    game = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false, defaultValue: "zerohour"),
                    kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    rating = table.Column<int>(type: "integer", nullable: false),
                    matches_played = table.Column<int>(type: "integer", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_player_ratings", x => new { x.user_id, x.game, x.kind });
                });

            migrationBuilder.CreateTable(
                name: "service_stats",
                columns: table => new
                {
                    day_of_year = table.Column<int>(type: "integer", nullable: false),
                    hour_of_day = table.Column<int>(type: "integer", nullable: false),
                    player_peak = table.Column<int>(type: "integer", nullable: false),
                    lobbies_peak = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_service_stats", x => new { x.day_of_year, x.hour_of_day });
                });

            migrationBuilder.CreateTable(
                name: "user_devices",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    hwid_0 = table.Column<string>(type: "varchar(128)", nullable: false),
                    hwid_1 = table.Column<string>(type: "varchar(128)", nullable: false),
                    hwid_2 = table.Column<string>(type: "varchar(128)", nullable: false),
                    ip_addr = table.Column<string>(type: "varchar(45)", nullable: false),
                    hwid_3 = table.Column<string>(type: "varchar(50)", nullable: false),
                    hwid_4 = table.Column<string>(type: "varchar(50)", nullable: false),
                    hwid_5 = table.Column<string>(type: "varchar(50)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_devices", x => new { x.user_id, x.hwid_0, x.hwid_1, x.hwid_2, x.ip_addr });
                });

            migrationBuilder.CreateTable(
                name: "user_recovery_codes",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    code_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    used_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_recovery_codes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "user_stats_v2",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    stats = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_stats_v2", x => x.user_id);
                    table.CheckConstraint("CK_user_stats_v2_stats_json_valid", "stats::json IS NOT NULL");
                });

            migrationBuilder.CreateTable(
                name: "user_token_state",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    session_type = table.Column<int>(type: "integer", nullable: false),
                    token_generation = table.Column<int>(type: "integer", nullable: false),
                    refresh_jti = table.Column<string>(type: "varchar(64)", nullable: false),
                    previous_refresh_jti = table.Column<string>(type: "varchar(64)", nullable: false),
                    previous_refresh_jti_expires = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_token_state", x => new { x.user_id, x.session_type });
                });

            migrationBuilder.CreateTable(
                name: "user_username_history",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    username = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name_tag = table.Column<int>(type: "integer", nullable: true),
                    changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    changed_by = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_username_history", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    AccountType = table.Column<int>(type: "integer", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: true),
                    LastLogin = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastIPAddress = table.Column<string>(type: "text", nullable: true),
                    FavoriteColor = table.Column<int>(type: "integer", nullable: false),
                    FavoriteSide = table.Column<int>(type: "integer", nullable: false),
                    IsAdmin = table.Column<bool>(type: "boolean", nullable: false),
                    IsBanned = table.Column<bool>(type: "boolean", nullable: false),
                    BanReason = table.Column<string>(type: "text", nullable: true),
                    BannedBy = table.Column<string>(type: "text", nullable: true),
                    BanVerifiedBy = table.Column<string>(type: "text", nullable: true),
                    BanAliases = table.Column<string>(type: "text", nullable: true),
                    username = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    username_normalized = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name_tag = table.Column<int>(type: "integer", nullable: false),
                    name_key = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    email_normalized = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    email_confirmed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    password_hash = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    security_stamp = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    authenticator_key = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    lockout_end_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    failed_sign_in_count = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_sign_in_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    renamed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    name_required_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "machines",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    machine_guid_id = table.Column<long>(type: "bigint", nullable: true),
                    mac_id = table.Column<long>(type: "bigint", nullable: true),
                    volume_serial_id = table.Column<long>(type: "bigint", nullable: true),
                    identifiers_key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    first_seen_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machines", x => x.id);
                    table.ForeignKey(
                        name: "FK_machines_devices_mac_id",
                        column: x => x.mac_id,
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_machines_devices_machine_guid_id",
                        column: x => x.machine_guid_id,
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_machines_devices_volume_serial_id",
                        column: x => x.volume_serial_id,
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "match_publications",
                columns: table => new
                {
                    match_id = table.Column<long>(type: "bigint", nullable: false),
                    next_attempt_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    published_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    last_error = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_match_publications", x => x.match_id);
                    table.ForeignKey(
                        name: "FK_match_publications_matches_match_id",
                        column: x => x.match_id,
                        principalTable: "matches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_agreements",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    document = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    agreed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_agreements", x => new { x.user_id, x.document, x.version });
                    table.ForeignKey(
                        name: "FK_user_agreements_users_user_id",
                        column: x => x.user_id,
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "machine_addresses",
                columns: table => new
                {
                    machine_id = table.Column<long>(type: "bigint", nullable: false),
                    ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: false),
                    first_seen_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sign_ins = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_machine_addresses", x => new { x.machine_id, x.ip });
                    table.ForeignKey(
                        name: "FK_machine_addresses_machines_machine_id",
                        column: x => x.machine_id,
                        principalTable: "machines",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "session_events",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    machine_id = table.Column<long>(type: "bigint", nullable: true),
                    kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    result = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    client = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    client_version = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    exe_crc = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    ip = table.Column<string>(type: "character varying(45)", maxLength: 45, nullable: false),
                    country = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_session_events", x => x.id);
                    table.ForeignKey(
                        name: "FK_session_events_machines_machine_id",
                        column: x => x.machine_id,
                        principalTable: "machines",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "match_players",
                columns: table => new
                {
                    match_id = table.Column<long>(type: "bigint", nullable: false),
                    slot = table.Column<short>(type: "smallint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: true),
                    team = table.Column<short>(type: "smallint", nullable: true),
                    side = table.Column<int>(type: "integer", nullable: true),
                    color = table.Column<int>(type: "integer", nullable: true),
                    result = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    details = table.Column<string>(type: "jsonb", nullable: true),
                    finished_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    session_event_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_match_players", x => new { x.match_id, x.slot });
                    table.ForeignKey(
                        name: "FK_match_players_matches_match_id",
                        column: x => x.match_id,
                        principalTable: "matches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_match_players_session_events_session_event_id",
                        column: x => x.session_event_id,
                        principalTable: "session_events",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "user_id_match_id_module_name",
                table: "ac_reviews_modules",
                columns: new[] { "user_id", "match_id", "module_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_devices_kind_value",
                table: "devices",
                columns: new[] { "kind", "value_hmac" });

            migrationBuilder.CreateIndex(
                name: "ix_devices_last_seen_at",
                table: "devices",
                column: "last_seen_at");

            migrationBuilder.CreateIndex(
                name: "ux_devices_user_kind_value",
                table: "devices",
                columns: new[] { "user_id", "kind", "value_hmac" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_friend_requests_to_user_id",
                table: "friend_requests",
                column: "to_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_friendships_user_id_high",
                table: "friendships",
                column: "user_id_high");

            migrationBuilder.CreateIndex(
                name: "ux_identities_provider_extern_uid",
                table: "identities",
                columns: new[] { "provider", "extern_uid" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_identities_user_id_provider",
                table: "identities",
                columns: new[] { "user_id", "provider" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_leaderboard_entries_user_id",
                table: "leaderboard_entries",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_machine_addresses_last_seen_at",
                table: "machine_addresses",
                column: "last_seen_at");

            migrationBuilder.CreateIndex(
                name: "ix_machines_last_seen_at",
                table: "machines",
                column: "last_seen_at");

            migrationBuilder.CreateIndex(
                name: "IX_machines_mac_id",
                table: "machines",
                column: "mac_id");

            migrationBuilder.CreateIndex(
                name: "IX_machines_machine_guid_id",
                table: "machines",
                column: "machine_guid_id");

            migrationBuilder.CreateIndex(
                name: "IX_machines_volume_serial_id",
                table: "machines",
                column: "volume_serial_id");

            migrationBuilder.CreateIndex(
                name: "ux_machines_user_identifiers",
                table: "machines",
                columns: new[] { "user_id", "identifiers_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_match_players_session_event_id",
                table: "match_players",
                column: "session_event_id");

            migrationBuilder.CreateIndex(
                name: "ix_match_players_user_finished",
                table: "match_players",
                columns: new[] { "user_id", "finished_at", "match_id" });

            migrationBuilder.CreateIndex(
                name: "ix_match_players_user_match",
                table: "match_players",
                columns: new[] { "user_id", "match_id" });

            migrationBuilder.CreateIndex(
                name: "ix_match_publications_pending",
                table: "match_publications",
                columns: new[] { "published_at", "next_attempt_at" });

            migrationBuilder.CreateIndex(
                name: "ix_matches_desync_finished",
                table: "matches",
                columns: new[] { "desynced", "finished_at", "id" },
                filter: "desynced");

            migrationBuilder.CreateIndex(
                name: "ix_matches_finished_at",
                table: "matches",
                columns: new[] { "finished_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_matches_game_finished",
                table: "matches",
                columns: new[] { "game", "finished_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_matches_map_finished",
                table: "matches",
                columns: new[] { "map_name", "finished_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_matches_rated_finished",
                table: "matches",
                columns: new[] { "track_stats", "finished_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_matches_started_at",
                table: "matches",
                column: "started_at");

            migrationBuilder.CreateIndex(
                name: "ix_matches_team_size_finished",
                table: "matches",
                columns: new[] { "team_size", "finished_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_matches_type_finished",
                table: "matches",
                columns: new[] { "lobby_type", "finished_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_player_ratings_leaderboard",
                table: "player_ratings",
                columns: new[] { "game", "kind", "rating", "user_id" },
                descending: new[] { false, false, true, false });

            migrationBuilder.CreateIndex(
                name: "ix_session_events_country_user",
                table: "session_events",
                columns: new[] { "country", "user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_session_events_created_at",
                table: "session_events",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_session_events_ip_user",
                table: "session_events",
                columns: new[] { "ip", "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_session_events_machine_id",
                table: "session_events",
                column: "machine_id");

            migrationBuilder.CreateIndex(
                name: "ix_session_events_user_created",
                table: "session_events",
                columns: new[] { "user_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_user_recovery_codes_user_id",
                table: "user_recovery_codes",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_username_history_user_id",
                table: "user_username_history",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_created_at",
                table: "users",
                columns: new[] { "created_at", "id" });

            migrationBuilder.CreateIndex(
                name: "ix_users_last_sign_in_at",
                table: "users",
                columns: new[] { "last_sign_in_at", "id" },
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "ux_users_email_normalized",
                table: "users",
                column: "email_normalized",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_users_name_key_name_tag",
                table: "users",
                columns: new[] { "name_key", "name_tag" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_users_username_normalized_name_tag",
                table: "users",
                columns: new[] { "username_normalized", "name_tag" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ac_reviews_crc");

            migrationBuilder.DropTable(
                name: "ac_reviews_modules");

            migrationBuilder.DropTable(
                name: "ac_reviews_new_account_games");

            migrationBuilder.DropTable(
                name: "ac_reviews_probes");

            migrationBuilder.DropTable(
                name: "blocks");

            migrationBuilder.DropTable(
                name: "connection_outcomes");

            migrationBuilder.DropTable(
                name: "daily_stats");

            migrationBuilder.DropTable(
                name: "friend_requests");

            migrationBuilder.DropTable(
                name: "friends");

            migrationBuilder.DropTable(
                name: "friendships");

            migrationBuilder.DropTable(
                name: "identities");

            migrationBuilder.DropTable(
                name: "leaderboard_daily");

            migrationBuilder.DropTable(
                name: "leaderboard_entries");

            migrationBuilder.DropTable(
                name: "leaderboard_monthly");

            migrationBuilder.DropTable(
                name: "leaderboard_yearly");

            migrationBuilder.DropTable(
                name: "machine_addresses");

            migrationBuilder.DropTable(
                name: "match_history");

            migrationBuilder.DropTable(
                name: "match_players");

            migrationBuilder.DropTable(
                name: "match_publications");

            migrationBuilder.DropTable(
                name: "player_network");

            migrationBuilder.DropTable(
                name: "player_preferences");

            migrationBuilder.DropTable(
                name: "player_ratings");

            migrationBuilder.DropTable(
                name: "service_stats");

            migrationBuilder.DropTable(
                name: "user_agreements");

            migrationBuilder.DropTable(
                name: "user_devices");

            migrationBuilder.DropTable(
                name: "user_recovery_codes");

            migrationBuilder.DropTable(
                name: "user_stats_v2");

            migrationBuilder.DropTable(
                name: "user_token_state");

            migrationBuilder.DropTable(
                name: "user_username_history");

            migrationBuilder.DropTable(
                name: "session_events");

            migrationBuilder.DropTable(
                name: "matches");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "machines");

            migrationBuilder.DropTable(
                name: "devices");
        }
    }
}
