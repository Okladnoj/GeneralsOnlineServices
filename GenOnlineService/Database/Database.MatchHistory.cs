/*
**    GeneralsOnline Game Services - Backend Services for Command & Conquer Generals Online: Zero Hour
**    Copyright (C) 2025  GeneralsOnline Development Team
**
**    This program is free software: you can redistribute it and/or modify
**    it under the terms of the GNU Affero General Public License as
**    published by the Free Software Foundation, either version 3 of the
**    License, or (at your option) any later version.
**
**    This program is distributed in the hope that it will be useful,
**    but WITHOUT ANY WARRANTY; without even the implied warranty of
**    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
**    GNU Affero General Public License for more details.
**
**    You should have received a copy of the GNU Affero General Public License
**    along with this program.  If not, see <https://www.gnu.org/licenses/>.
*/

using GenOnlineService;
using GenOnlineService.Controllers;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

public class MatchHistoryEntry
{
	public long MatchId { get; set; }
	public long Owner { get; set; }
	public string Name { get; set; } = string.Empty;
	public bool Finished { get; set; }
	public DateTime Started { get; set; }
	public DateTime TimeFinished { get; set; }
	public string MapName { get; set; } = string.Empty;
	public bool MapOfficial { get; set; }
	public string MatchRosterType { get; set; } = string.Empty;
	public ELobbyType? LobbyType { get; set; } = null;
	public bool VanillaTeams { get; set; }
	public uint StartingCash { get; set; }
	public bool LimitSuperweapons { get; set; }
	public bool TrackStats { get; set; }
	public bool AllowObservers { get; set; }
	public ushort MaxCamHeight { get; set; }
	public uint ExeCRC { get; set; }
	public uint IniCRC { get; set; }
	public string? MapPath { get; set; }
	// JSON slots
	public string? MemberSlot0 { get; set; }
	public string? MemberSlot1 { get; set; }
	public string? MemberSlot2 { get; set; }
	public string? MemberSlot3 { get; set; }
	public string? MemberSlot4 { get; set; }
	public string? MemberSlot5 { get; set; }
	public string? MemberSlot6 { get; set; }
	public string? MemberSlot7 { get; set; }
}

public class MatchHistoryConfiguration : IEntityTypeConfiguration<MatchHistoryEntry>
{
	public void Configure(EntityTypeBuilder<MatchHistoryEntry> entity)
	{
		entity.ToTable("match_history");

		entity.HasKey(e => e.MatchId);

		entity.Property(e => e.MatchId)
			.HasColumnName("match_id")
			.ValueGeneratedOnAdd();

		entity.Property(e => e.Owner)
			.HasColumnName("owner");

		entity.Property(e => e.Name)
			.HasColumnName("name")
			.HasMaxLength(64)
			.IsRequired();

		entity.Property(e => e.Finished)
			.HasColumnName("finished");

		entity.Property(e => e.Started)
			.HasColumnName("started")
			.HasColumnType("datetime")
			.HasDefaultValueSql("current_timestamp()");

		entity.Property(e => e.TimeFinished)
			.HasColumnName("time_finished")
			.HasColumnType("datetime")
			.HasDefaultValueSql("current_timestamp()");

		entity.Property(e => e.MapName)
			.HasColumnName("map_name")
			.HasMaxLength(128)
			.IsRequired();

		entity.Property(e => e.MapOfficial)
			.HasColumnName("map_official");

		entity.Property(e => e.MatchRosterType)
			.HasColumnName("match_roster_type")
			.HasMaxLength(32)
			.HasDefaultValue("");

		entity.Property(e => e.LobbyType)
			.HasColumnName("lobby_type")
			.HasConversion<byte?>()
			.HasColumnType("tinyint unsigned");

		entity.Property(e => e.VanillaTeams)
			.HasColumnName("vanilla_teams");

		entity.Property(e => e.StartingCash)
			.HasColumnName("starting_cash")
			.HasColumnType("int unsigned");

		entity.Property(e => e.LimitSuperweapons)
			.HasColumnName("limit_superweapons");

		entity.Property(e => e.TrackStats)
			.HasColumnName("track_stats");

		entity.Property(e => e.AllowObservers)
			.HasColumnName("allow_observers");

		entity.Property(e => e.MaxCamHeight)
			.HasColumnName("max_cam_height")
			.HasColumnType("smallint unsigned");

		entity.Property(e => e.ExeCRC)
			.HasColumnName("exe_crc")
			.HasColumnType("int unsigned");

		entity.Property(e => e.IniCRC)
			.HasColumnName("ini_crc")
			.HasColumnType("int unsigned");

		entity.Property(e => e.MapPath)
			.HasColumnName("map_path")
			.HasMaxLength(128);

		// JSON columns
		for (int i = 0; i < 8; i++)
		{
			entity.Property<string?>($"MemberSlot{i}")
				.HasColumnName($"member_slot_{i}")
				.HasColumnType("longtext")
				.HasCharSet("utf8mb4")
				.HasCollation("utf8mb4_bin");
		}
	}
}

public static class MatchResults
{
	public const string Win = "win";
	public const string Loss = "loss";
}

public class Match
{
	// History columns are narrower than the live lobby limits (255/255/512); stored values are clamped (see TextSanitizer)
	public const int NameMaxLength = 64;
	public const int MapNameMaxLength = 128;
	public const int MapPathMaxLength = 256;

	public long Id { get; set; }

	public long? OwnerUserId { get; set; }

	public string Name { get; set; } = string.Empty;
	public ELobbyType? LobbyType { get; set; }
	public string RosterType { get; set; } = string.Empty;
	public string MapName { get; set; } = string.Empty;
	public string? MapPath { get; set; }
	public bool IsOfficialMap { get; set; }
	public bool VanillaTeams { get; set; }
	public uint StartingCash { get; set; }
	public bool LimitSuperweapons { get; set; }
	public bool TrackStats { get; set; }
	public bool AllowObservers { get; set; }
	public ushort MaxCamHeight { get; set; }

	// zerohour or generals from the client build, null for matches stored before the game was recorded
	public string? Game { get; set; }

	public uint ExeCrc { get; set; }
	public uint IniCrc { get; set; }
	public DateTime StartedAt { get; set; }
	public DateTime? FinishedAt { get; set; }

	// The most active players on one team, a player without a team counting as a team of 1, set when the match finishes
	public short? TeamSize { get; set; }
	public bool Desynced { get; set; }

	// An AI played a slot: such a match is kept for its players, and counts for no ladder, rating or army statistic
	public bool HasAi { get; set; }

	public List<MatchPlayer> Players { get; set; } = new();
}

// user_id is null for AI slots and users that were not imported
public class MatchPlayer
{
	public long MatchId { get; set; }
	public short Slot { get; set; }
	public long? UserId { get; set; }
	public short? Team { get; set; }
	public int? Side { get; set; }
	public int? Color { get; set; }

	public string? Result { get; set; }

	public string? Details { get; set; }

	// A copy of matches.finished_at so a player's history pages on one index
	public DateTime? FinishedAt { get; set; }

	// The session start event of the game session that played this slot, null for a slot without one and after the event is purged
	public long? SessionEventId { get; set; }
}

public sealed class MatchPlayerDetails
{
	public string display_name { get; set; } = string.Empty;
	public EPlayerType slot_state { get; set; } = EPlayerType.SLOT_CLOSED;
	public int startpos { get; set; } = -1;
	public int buildings_built { get; set; }
	public int buildings_killed { get; set; }
	public int buildings_lost { get; set; }
	public int units_built { get; set; }
	public int units_killed { get; set; }
	public int units_lost { get; set; }
	public int total_money { get; set; }
	public bool desynced { get; set; }
	public uint? duration { get; set; }
	public List<MemberMetadataModel> metadata { get; set; } = new();
}

public enum MatchFeedSort { FinishedAt, Id }

// Faction and Result apply to the row of the first player
public sealed record MatchFeedFilter
{
	public IReadOnlyList<long> Players { get; init; } = [];
	public string? Map { get; init; }
	public ELobbyType? Type { get; init; }
	public bool? Rated { get; init; }
	public short? TeamSize { get; init; }
	public bool? Desync { get; init; }
	public DateTime? FinishedAfter { get; init; }
	public DateTime? FinishedBefore { get; init; }
	public int? DurationMin { get; init; }
	public int? DurationMax { get; init; }
	public string? Game { get; init; }
	public int? Side { get; init; }
	public string? Result { get; init; }
}

// FinishedAt is not used by the id sort
public readonly record struct MatchFeedKey(DateTime FinishedAt, long Id);

// Boundary is the key of the row the page continues from, Backward reads the page before it
public sealed record MatchFeedQuery(MatchFeedFilter Filter, MatchFeedSort Sort, bool Descending, int PerPage, MatchFeedKey? Boundary = null, bool Backward = false);

public sealed class MatchFeedRow
{
	public long Id { get; set; }
	public DateTime? FinishedAt { get; set; }
	public DateTime StartedAt { get; set; }
	public string MapName { get; set; } = string.Empty;
	public ELobbyType? LobbyType { get; set; }
	public bool TrackStats { get; set; }
	public short? TeamSize { get; set; }
	public bool Desynced { get; set; }
	public string? Game { get; set; }
}

public class MatchPublication
{
	public long MatchId { get; set; }
	public DateTime? NextAttemptAt { get; set; }
	public DateTime? PublishedAt { get; set; }
	public int Attempts { get; set; }
	public string? LastError { get; set; }
}

public sealed class LobbyTypeConverter : ValueConverter<ELobbyType, string>
{
	public LobbyTypeConverter()
		: base(v => ToStore(v), v => FromStore(v))
	{
	}

	public static string ToStore(ELobbyType value) => value switch
	{
		ELobbyType.CustomGame => "custom_game",
		ELobbyType.QuickMatch => "quick_match",
		_ => throw new ArgumentOutOfRangeException(nameof(value))
	};

	public static ELobbyType FromStore(string value) => value switch
	{
		"custom_game" => ELobbyType.CustomGame,
		"quick_match" => ELobbyType.QuickMatch,
		_ => throw new InvalidOperationException($"Unknown lobby type \"{value}\".")
	};
}

public class MatchConfiguration : IEntityTypeConfiguration<Match>
{
	private readonly bool m_partialIndexes;

	// PostgreSQL keeps the desync index partial, MySQL has no partial indexes
	public MatchConfiguration(bool partialIndexes = false)
	{
		m_partialIndexes = partialIndexes;
	}

	public void Configure(EntityTypeBuilder<Match> entity)
	{
		entity.ToTable("matches");

		entity.HasKey(e => e.Id);

		entity.HasIndex(e => new { e.FinishedAt, e.Id }).HasDatabaseName("ix_matches_finished_at");
		entity.HasIndex(e => e.StartedAt).HasDatabaseName("ix_matches_started_at");
		entity.HasIndex(e => new { e.MapName, e.FinishedAt, e.Id }).HasDatabaseName("ix_matches_map_finished");
		entity.HasIndex(e => new { e.LobbyType, e.FinishedAt, e.Id }).HasDatabaseName("ix_matches_type_finished");
		entity.HasIndex(e => new { e.TrackStats, e.FinishedAt, e.Id }).HasDatabaseName("ix_matches_rated_finished");
		entity.HasIndex(e => new { e.TeamSize, e.FinishedAt, e.Id }).HasDatabaseName("ix_matches_team_size_finished");
		entity.HasIndex(e => new { e.Game, e.FinishedAt, e.Id }).HasDatabaseName("ix_matches_game_finished");
		IndexBuilder<Match> desync = entity.HasIndex(e => new { e.Desynced, e.FinishedAt, e.Id }).HasDatabaseName("ix_matches_desync_finished");
		if (m_partialIndexes)
		{
			desync.HasFilter("desynced");
		}

		entity.HasMany(e => e.Players).WithOne().HasForeignKey(p => p.MatchId).OnDelete(DeleteBehavior.Cascade);

		// The service sets every new id itself (snowflake ids from MatchIdGenerator), older matches keep their sequential ids.
		// The column has no identity / AUTO_INCREMENT: an insert without an id fails instead of taking a value next to a snowflake.
		entity.Property(e => e.Id).HasColumnName("id").ValueGeneratedNever();
		entity.Property(e => e.OwnerUserId).HasColumnName("owner_user_id");
		entity.Property(e => e.Name).HasColumnName("name").HasMaxLength(Match.NameMaxLength);
		entity.Property(e => e.LobbyType).HasColumnName("lobby_type").HasMaxLength(16).HasConversion(new LobbyTypeConverter());
		entity.Property(e => e.RosterType).HasColumnName("roster_type").HasMaxLength(32);
		entity.Property(e => e.MapName).HasColumnName("map_name").HasMaxLength(Match.MapNameMaxLength);
		entity.Property(e => e.MapPath).HasColumnName("map_path").HasMaxLength(Match.MapPathMaxLength);
		entity.Property(e => e.IsOfficialMap).HasColumnName("is_official_map");
		entity.Property(e => e.VanillaTeams).HasColumnName("vanilla_teams");
		entity.Property(e => e.StartingCash).HasColumnName("starting_cash");
		entity.Property(e => e.LimitSuperweapons).HasColumnName("limit_superweapons");
		entity.Property(e => e.TrackStats).HasColumnName("track_stats");
		entity.Property(e => e.AllowObservers).HasColumnName("allow_observers");
		entity.Property(e => e.MaxCamHeight).HasColumnName("max_cam_height");
		entity.Property(e => e.Game).HasColumnName("game").HasMaxLength(16);
		entity.Property(e => e.ExeCrc).HasColumnName("exe_crc");
		entity.Property(e => e.IniCrc).HasColumnName("ini_crc");
		entity.Property(e => e.StartedAt).HasColumnName("started_at");
		entity.Property(e => e.FinishedAt).HasColumnName("finished_at");
		entity.Property(e => e.TeamSize).HasColumnName("team_size");
		entity.Property(e => e.Desynced).HasColumnName("desynced");
		entity.Property(e => e.HasAi).HasColumnName("has_ai");
	}
}

public class MatchPlayerConfiguration : IEntityTypeConfiguration<MatchPlayer>
{
	public void Configure(EntityTypeBuilder<MatchPlayer> entity)
	{
		entity.ToTable("match_players");

		entity.HasKey(e => new { e.MatchId, e.Slot });
		entity.HasIndex(e => new { e.UserId, e.MatchId }).HasDatabaseName("ix_match_players_user_match");
		entity.HasIndex(e => new { e.UserId, e.FinishedAt, e.MatchId }).HasDatabaseName("ix_match_players_user_finished");
		entity.HasIndex(e => e.SessionEventId).HasDatabaseName("ix_match_players_session_event_id");
		entity.HasOne<SessionEvent>().WithMany().HasForeignKey(e => e.SessionEventId).OnDelete(DeleteBehavior.SetNull);

		entity.Property(e => e.MatchId).HasColumnName("match_id");
		entity.Property(e => e.Slot).HasColumnName("slot");
		entity.Property(e => e.UserId).HasColumnName("user_id");
		entity.Property(e => e.Team).HasColumnName("team");
		entity.Property(e => e.Side).HasColumnName("side");
		entity.Property(e => e.Color).HasColumnName("color");
		entity.Property(e => e.Result).HasColumnName("result").HasMaxLength(16);
		entity.Property(e => e.Details).HasColumnName("details");
		entity.Property(e => e.FinishedAt).HasColumnName("finished_at");
		entity.Property(e => e.SessionEventId).HasColumnName("session_event_id");
	}
}

public class MatchPublicationConfiguration : IEntityTypeConfiguration<MatchPublication>
{
	public void Configure(EntityTypeBuilder<MatchPublication> entity)
	{
		entity.ToTable("match_publications");

		entity.HasKey(e => e.MatchId);
		entity.HasIndex(e => new { e.PublishedAt, e.NextAttemptAt }).HasDatabaseName("ix_match_publications_pending");
		entity.HasOne<Match>().WithOne().HasForeignKey<MatchPublication>(e => e.MatchId).OnDelete(DeleteBehavior.Cascade);

		entity.Property(e => e.MatchId).HasColumnName("match_id").ValueGeneratedNever();
		entity.Property(e => e.NextAttemptAt).HasColumnName("next_attempt_at");
		entity.Property(e => e.PublishedAt).HasColumnName("published_at");
		entity.Property(e => e.Attempts).HasColumnName("attempts");
		entity.Property(e => e.LastError).HasColumnName("last_error").HasMaxLength(512);
	}
}

// Matches and wins per playable side; index is side - 2
public class FactionStatsStructure
{
	public const int numSides = 12;
	public int[] matches { get; set; } = new int[numSides];
	public int[] wins { get; set; } = new int[numSides];
}

namespace GenOnlineService
{

	public enum EScreenshotType
	{
		NONE = -1,
		SCREENSHOT_TYPE_LOADSCREEN = 0,
		SCREENSHOT_TYPE_GAMEPLAY = 1,
		SCREENSHOT_TYPE_SCORESCREEN = 2
	}


	public enum EMetadataFileType
	{
		UNKNOWN = -1,
		FILE_TYPE_SCREENSHOT = 0,
		FILE_TYPE_REPLAY = 1,
		FILE_TYPE_STATS = 2
	};

	public enum EMetadataFileStatus
	{
		FILE_STATUS_ISSUED = 0,
		FILE_STATUS_UPLOADED = 1,
		FILE_STATUS_FAILED = 2,
		FILE_STATUS_MISSING = 3
	};

	public struct MemberMetadataModel
	{
		public string file_name { get; set; }

		// The object key in the storage bucket, absent for files stored before keys were recorded
		public string? file_key { get; set; }

		// Absent for files stored before statuses were recorded
		public EMetadataFileStatus? file_status { get; set; }

		public DateTime? file_expires_at { get; set; }

		public long? file_size { get; set; }
		public string? file_etag { get; set; }
		public DateTime? file_verified_at { get; set; }

		public string? file_failure_reason { get; set; }
		public int? file_failure_http_status { get; set; }
		public string? file_failure_detail { get; set; }
		public EMetadataFileType file_type { get; set; }
	}

	// Handles JSON booleans stored as integers (0/1) by older versions of the service.
	public sealed class BoolFromIntConverter : JsonConverter<bool>
	{
		public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
		{
			if (reader.TokenType == JsonTokenType.Number)
				return reader.GetInt32() != 0;
			return reader.GetBoolean();
		}

		public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options)
			=> writer.WriteBooleanValue(value);
	}

	public struct MatchdataMemberModel
	{
		public Int64 user_id { get; set; } = -1;            // bigint(20) NOT NULL
		public string display_name { get; set; } = String.Empty;    // varchar(32) NOT NULL
		public EPlayerType slot_state { get; set; } = EPlayerType.SLOT_CLOSED;        // smallint(6) unsigned NOT NULL
		public int side { get; set; } = -1;                 // int(2) NOT NULL
		public int color { get; set; } = -1;                // int(2) NOT NULL
		public int team { get; set; } = -1;                 // int(1) NOT NULL
		public int startpos { get; set; } = -1;             // int(1) NOT NULL
		public int buildings_built { get; set; } = 0;     // int(11) DEFAULT NULL
		public int buildings_killed { get; set; } = 0;     // int(11) DEFAULT NULL
		public int buildings_lost { get; set; } = 0;       // int(11) DEFAULT NULL
		public int units_built { get; set; } = 0;          // int(11) DEFAULT NULL
		public int units_killed { get; set; } = 0;         // int(11) DEFAULT NULL
		public int units_lost { get; set; } = 0;           // int(11) DEFAULT NULL
		public int total_money { get; set; } = 0;          // int(11) DEFAULT NULL

		[JsonConverter(typeof(BoolFromIntConverter))]
		public bool won { get; set; } = false;                // tinyint(4) DEFAULT NULL
		
        [JsonConverter(typeof(BoolFromIntConverter))]
		public bool desynced {get; set; } = false;

		public uint? duration { get; set; } = null;

		public List<MemberMetadataModel> metadata { get; set; } = new List<MemberMetadataModel>();

		public MatchdataMemberModel()
		{
		}
	}
}

namespace Database
{
	public readonly record struct ExternalPublicationWorkItem(long MatchId, int Attempt);

	// TODO_EFCORE: Consider moving to zero-serialization model
	public static class MatchHistory
	{
		private static readonly Expression<Func<MatchHistoryEntry, string?>>[] _slotSelectors =
	{
			m => m.MemberSlot0,
			m => m.MemberSlot1,
			m => m.MemberSlot2,
			m => m.MemberSlot3,
			m => m.MemberSlot4,
			m => m.MemberSlot5,
			m => m.MemberSlot6,
			m => m.MemberSlot7
		};


		private static Action<Microsoft.EntityFrameworkCore.Query.UpdateSettersBuilder<MatchHistoryEntry>>
	BuildSetter(int slotIndex, string? json)
		{
			return slotIndex switch
			{
				0 => s => s.SetProperty(m => m.MemberSlot0, json),
				1 => s => s.SetProperty(m => m.MemberSlot1, json),
				2 => s => s.SetProperty(m => m.MemberSlot2, json),
				3 => s => s.SetProperty(m => m.MemberSlot3, json),
				4 => s => s.SetProperty(m => m.MemberSlot4, json),
				5 => s => s.SetProperty(m => m.MemberSlot5, json),
				6 => s => s.SetProperty(m => m.MemberSlot6, json),
				7 => s => s.SetProperty(m => m.MemberSlot7, json),
				_ => throw new ArgumentOutOfRangeException(nameof(slotIndex))
			};
		}




		private static async Task<string?> _getMemberSlot(
			AppDbContext db,
			long matchId,
			int slotIndex,
			CancellationToken cancellationToken = default)
		{
			if (slotIndex < 0 || slotIndex > 7)
				return null;

			return await db.MatchHistory
				.Where(m => m.MatchId == matchId)
				.Select(_slotSelectors[slotIndex])
				.FirstOrDefaultAsync(cancellationToken);
		}



		private static readonly Func<AppDbContext, Task<long?>> _getHighestMatchId =
			EF.CompileAsyncQuery(
				(AppDbContext db) =>
					db.MatchHistory
					  .Max(m => (long?)m.MatchId)
			);

		private static readonly Func<AppDbContext, DateTime, int, IAsyncEnumerable<MatchHistoryEntry>> _getMatchesSince =
			EF.CompileAsyncQuery(
				(AppDbContext db, DateTime since, int maxLobbiesPerRequest) =>
					db.MatchHistory
					  .Where(m => m.Finished && m.TimeFinished >= since)
					  .OrderBy(m => m.TimeFinished)
					  .ThenBy(m => m.MatchId)
					  .Take(maxLobbiesPerRequest)
			);
		private static readonly ILogger s_log = AppLog.For(typeof(MatchHistory));

		private const int SlotCount = 8;

		public static MatchPlayerDetails ReadDetails(string? json)
		{
			if (string.IsNullOrEmpty(json))
				return new MatchPlayerDetails();

			return JsonSerializer.Deserialize<MatchPlayerDetails>(json) ?? new MatchPlayerDetails();
		}

		public static string WriteDetails(MatchPlayerDetails details)
		{
			return JsonSerializer.Serialize(details);
		}

		// The API shape of a slot; slots without a user report user_id -1
		public static MatchdataMemberModel ToMemberModel(MatchPlayer player)
		{
			MatchPlayerDetails details = ReadDetails(player.Details);

			return new MatchdataMemberModel
			{
				user_id = player.UserId ?? -1,
				display_name = details.display_name,
				slot_state = details.slot_state,
				side = player.Side ?? -1,
				color = player.Color ?? -1,
				team = player.Team ?? -1,
				startpos = details.startpos,
				buildings_built = details.buildings_built,
				buildings_killed = details.buildings_killed,
				buildings_lost = details.buildings_lost,
				units_built = details.units_built,
				units_killed = details.units_killed,
				units_lost = details.units_lost,
				total_money = details.total_money,
				won = player.Result == MatchResults.Win,
				desynced = details.desynced,
				duration = details.duration,
				metadata = details.metadata ?? new List<MemberMetadataModel>()
			};
		}

		private static async Task<MatchPlayer?> GetPlayer(AppDbContext db, long matchId, int slotIndex, CancellationToken cancellationToken = default)
		{
			return await db.MatchPlayers.AsTracking()
				.FirstOrDefaultAsync(p => p.MatchId == matchId && p.Slot == (short)slotIndex, cancellationToken);
		}

		// The duration is stored only by a player report, so a missing one marks the first report even after the server decided the winner
		internal static bool OutcomeChanged(MatchPlayerDetails stored, string? storedResult, bool won, bool desynced, uint duration)
		{
			return stored.duration != duration || stored.desynced != desynced || storedResult != (won ? MatchResults.Win : MatchResults.Loss);
		}



		public static async Task CommitPlayerOutcome(
	AppDbContext db,
	int slotIndex,
	ulong matchId,
	int side,
	int buildingsBuilt,
	int buildingsKilled,
	int buildingsLost,
	int unitsBuilt,
	int unitsKilled,
	int unitsLost,
	int totalMoney,
	bool won,
	bool desynced,
	uint duration)
		{
			if (slotIndex < 0 || slotIndex > 7)
				return;

			try
			{
				// 1. Load JSON for this slot
				string? json = await _getMemberSlot(db, (long)matchId, slotIndex);
				if (string.IsNullOrEmpty(json))
					return;

				// 2. Deserialize
				MatchdataMemberModel? modelNullable = JsonSerializer.Deserialize<MatchdataMemberModel?>(json);
				if (modelNullable == null)
					return;

				// 3. Update fields
				MatchdataMemberModel model = modelNullable.Value;
				model.side = side;
				model.buildings_built = buildingsBuilt;
				model.buildings_killed = buildingsKilled;
				model.buildings_lost = buildingsLost;
				model.units_built = unitsBuilt;
				model.units_killed = unitsKilled;
				model.units_lost = unitsLost;
				model.total_money = totalMoney;
				model.won = won;
				model.desynced = desynced;
				model.duration = duration;

				// 4. Serialize back
				string updatedJson = JsonSerializer.Serialize(model);

				// 5. Update DB (single SQL UPDATE)
				await _updateMemberSlot(db, (long)matchId, slotIndex, updatedJson);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] CommitPlayerOutcome failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
			}
		}

		public static async Task _updateMemberSlot(
	AppDbContext db, long matchId, int slotIndex, string? json)
		{
			var setter = BuildSetter(slotIndex, json);

			await db.MatchHistory
				.Where(m => m.MatchId == matchId)
				.ExecuteUpdateAsync(setter);
		}

		// Observers keep the random side (-2), and a player without a team counts as a team of 1
		public static short? TeamSizeOf(IEnumerable<MatchPlayer> players)
		{
			int[] sizes = players.Where(p => p.Side != -2)
				.GroupBy(p => p.Team is short team && team >= 0 ? team : -1 - p.Slot)
				.Select(team => team.Count())
				.ToArray();
			return sizes.Length == 0 ? null : (short)sizes.Max();
		}

		// The import and the catch up store from the players what FinishMatch stores, a desync counting before the finish too
		internal static void FillFinish(Match match)
		{
			match.Desynced = match.Desynced || match.Players.Any(p => ReadDetails(p.Details).desynced);
			if (match.FinishedAt == null)
			{
				return;
			}
			match.TeamSize = TeamSizeOf(match.Players);
			foreach (MatchPlayer player in match.Players)
			{
				player.FinishedAt = match.FinishedAt;
			}
		}

		// Matches an older release finished during a deploy carry no player finish time, so the per player feed misses them until this fills them
		public static async Task<int> CatchUpFinishedMatches(AppDbContext db, int batchSize = 500, CancellationToken cancellationToken = default)
		{
			int filled = 0;
			long after = long.MinValue;
			while (true)
			{
				List<long> ids = await db.Matches.AsNoTracking()
					.Where(m => m.Id > after && m.FinishedAt != null && db.MatchPlayers.Any(p => p.MatchId == m.Id && p.FinishedAt == null))
					.OrderBy(m => m.Id)
					.Select(m => m.Id)
					.Take(batchSize)
					.ToListAsync(cancellationToken);
				if (ids.Count == 0)
				{
					return filled;
				}
				after = ids[^1];

				List<Match> matches = await db.Matches.AsNoTracking().Include(m => m.Players).Where(m => ids.Contains(m.Id)).ToListAsync(cancellationToken);
				foreach (Match match in matches)
				{
					FillFinish(match);
					long id = match.Id;
					short? teamSize = match.TeamSize;
					bool desynced = match.Desynced;
					DateTime finished = match.FinishedAt!.Value;
					await db.Matches.Where(m => m.Id == id)
						.ExecuteUpdateAsync(s => s.SetProperty(m => m.TeamSize, teamSize).SetProperty(m => m.Desynced, m => m.Desynced || desynced), cancellationToken);
					await db.MatchPlayers.Where(p => p.MatchId == id && p.FinishedAt == null)
						.ExecuteUpdateAsync(s => s.SetProperty(p => p.FinishedAt, finished), cancellationToken);
					filled++;
				}
			}
		}

		private static string ComputeRosterType(Dictionary<int, int> playersPerTeam)
		{
			int noTeamCount = playersPerTeam.GetValueOrDefault(-1, 0);

			var groups = playersPerTeam
				.Where(kv => kv.Key != -1)
				.Select(kv => kv.Value)
				.Concat(Enumerable.Repeat(1, noTeamCount))
				.OrderBy(c => c)
				.ToList();

			int activePlayers = groups.Sum();

			if (activePlayers == 0 || groups.Count == 1)
			{
				return "Unknown";
			}

			if (activePlayers > 2 && groups.All(c => c == 1))
			{
				return $"{activePlayers} Player FFA";
			}

			return string.Join("v", groups);
		}


		public static async Task<ulong> CreatePlaceholderMatchHistory(
	AppDbContext db,
	GenOnlineService.Lobby lobby)
		{
			if (lobby == null)
				return 0;

			try
			{
				// Build member JSON array
				string?[] jsonSlots = new string?[8];

				Dictionary<int, int> playersPerTeam = new();

				foreach (var member in lobby.Members)
				{
					if (member.SlotState == EPlayerType.SLOT_OPEN ||
						member.SlotState == EPlayerType.SLOT_CLOSED)
						continue;

					var model = new MatchdataMemberModel
					{
						user_id = member.UserID,
						display_name = member.DisplayName,
						slot_state = member.SlotState,
						side = member.Side,
						color = member.Color,
						team = member.Team,
						startpos = member.StartingPosition,
						buildings_built = 0,
						buildings_killed = 0,
						buildings_lost = 0,
						units_built = 0,
						units_killed = 0,
						units_lost = 0,
						total_money = 0,
						won = false
					};

					jsonSlots[member.SlotIndex] = JsonSerializer.Serialize(model);

					// Observers are not active players
					// This function runs at the start of a match, before observers are assigned
					// their actual side value. Observers have PLAYERTEMPLATE_RANDOM (-2) at this
					// point, so use that value to identify and exclude them.
					if (model.side != -2)
					{
						if (playersPerTeam.ContainsKey(model.team))
						{
							playersPerTeam[model.team]++;
						}
						else
						{
							playersPerTeam[model.team] = 1;
						}
					}
				}

				// Determine roster type
				string rosterType = ComputeRosterType(playersPerTeam);

				// Build EF entity
				var entity = new MatchHistoryEntry
				{
					Owner = lobby.Owner,
					Name = lobby.Name,
					MapName = lobby.MapName,
					MapPath = lobby.MapPath,
					MapOfficial = lobby.IsMapOfficial,
					MatchRosterType = rosterType,
					LobbyType = lobby.LobbyType,
					VanillaTeams = lobby.IsVanillaTeamsOnly,
					StartingCash = lobby.StartingCash,
					LimitSuperweapons = lobby.IsLimitSuperweapons,
					TrackStats = lobby.IsTrackingStats,
					AllowObservers = lobby.AllowObservers,
					MaxCamHeight = lobby.MaximumCameraHeight,
					ExeCRC = lobby.ExeCRC,
					IniCRC = lobby.IniCRC,

					MemberSlot0 = jsonSlots[0],
					MemberSlot1 = jsonSlots[1],
					MemberSlot2 = jsonSlots[2],
					MemberSlot3 = jsonSlots[3],
					MemberSlot4 = jsonSlots[4],
					MemberSlot5 = jsonSlots[5],
					MemberSlot6 = jsonSlots[6],
					MemberSlot7 = jsonSlots[7]
				};

				// Add entity to DbSet
				db.MatchHistory.Add(entity);

				// Save
				await db.SaveChangesAsync();

				ulong id = (ulong)entity.MatchId;
				lobby.SetMatchID(id);

				return id;
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] CreatePlaceholderMatchHistory failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
				return 0;
			}
		}

		public static string? StoredGameOf(string game) => game is ClientGames.ZeroHour or ClientGames.Generals ? game : null;

		public static bool IsAi(EPlayerType slotState) => slotState is EPlayerType.SLOT_EASY_AI or EPlayerType.SLOT_MED_AI or EPlayerType.SLOT_BRUTAL_AI;

		// The lobby keeps no name for an AI, so the match names it after its difficulty
		public static string AiName(EPlayerType slotState) => slotState switch
		{
			EPlayerType.SLOT_EASY_AI => "Easy AI",
			EPlayerType.SLOT_MED_AI => "Medium AI",
			EPlayerType.SLOT_BRUTAL_AI => "Brutal AI",
			_ => String.Empty
		};

		/// <summary>
		/// The slots allowed to win the timestamp fallback below. A player who reported won=false has
		/// conceded, so when they disconnected says nothing about the result - drop them and let the
		/// remaining player take it. Only a reported LOSS drops a player: a reported win that never
		/// reached the row is why we are in this fallback at all, and must not count against them.
		///
		/// 1v1 only. In teams or FFA a concession does not identify a winner, so those keep comparing
		/// every active slot as before. Same if every player conceded, or if none did - there is either
		/// nothing left to choose between or nothing to go on.
		/// </summary>
		public static List<int> BuildFallbackCandidates(
			IReadOnlyDictionary<int, MatchdataMemberModel> members,
			string strMatchRosterType,
			IReadOnlyDictionary<Int64, bool> reportedOutcomes)
		{
			// Observers and AI/placeholder slots (user_id <= 0) never quit the game and must not be
			// selected as "last to leave = winner" - the same filter the fallback loop applies.
			List<int> lstActiveSlots = new();
			List<int> lstCandidateSlots = new();

			foreach (var member in members)
			{
				if (member.Value.side == Constants.OBSERVER_SIDE_VALUE || member.Value.user_id <= 0)
					continue;

				lstActiveSlots.Add(member.Key);

				if (reportedOutcomes.TryGetValue(member.Value.user_id, out bool bReportedWon) && !bReportedWon)
					continue;

				lstCandidateSlots.Add(member.Key);
			}

			// Roster type was computed back at match start, so leaving early cannot change it. The slot
			// count is checked too, in case the stored value and the actual slots disagree.
			if (strMatchRosterType != "1v1" || lstActiveSlots.Count != 2)
				return lstActiveSlots;

			return lstCandidateSlots.Count > 0 ? lstCandidateSlots : lstActiveSlots;
		}

		// Every client compares CRCs, so a real desync is reported on both sides and one side alone cannot void a match
		public static bool IsConfirmedDesync(IReadOnlyDictionary<int, MatchdataMemberModel> members)
		{
			return members
				.Where(m => m.Value.desynced && m.Value.side != Constants.OBSERVER_SIDE_VALUE)
				.Select(m => m.Value.team != -1 ? m.Value.team : -1000 - m.Key)
				.Distinct()
				.Count() >= 2;
		}

		private static int GroupOf(int slot, MatchdataMemberModel member) => member.team != -1 ? member.team : -1000 - slot;

		/// <summary>
		/// Decides a match with AI that no human reported winning, where the abandon timestamps cannot: an AI never
		/// leaves, so "last human to leave" would hand a win to players who lost to it. Null when the rule does not apply
		/// and the timestamp fallback should run (no AI, or humans on opposing sides with a report still missing).
		///
		/// It applies when every active human reported a loss, or when the humans all share one side so there is no human
		/// opponent to compare them with. No human wins either way. The AI side takes the win only when every human
		/// reported a loss and exactly one side has no human on it; otherwise nobody is known to have won.
		/// </summary>
		public static IReadOnlySet<int>? WinnersAgainstAi(
			IReadOnlyDictionary<int, MatchdataMemberModel> members,
			IReadOnlyDictionary<Int64, bool> reportedOutcomes)
		{
			var active = members.Where(m => m.Value.side != Constants.OBSERVER_SIDE_VALUE).ToList();
			var ai = active.Where(m => IsAi(m.Value.slot_state)).ToList();
			var humans = active.Where(m => m.Value.user_id > 0).ToList();
			if (ai.Count == 0 || humans.Count == 0)
				return null;

			HashSet<int> humanSides = humans.Select(m => GroupOf(m.Key, m.Value)).ToHashSet();
			bool everyHumanLost = humans.All(m => reportedOutcomes.TryGetValue(m.Value.user_id, out bool won) && !won);
			if (!everyHumanLost && humanSides.Count > 1)
				return null;

			var aiSides = ai.Where(m => !humanSides.Contains(GroupOf(m.Key, m.Value))).GroupBy(m => GroupOf(m.Key, m.Value)).ToList();
			return everyHumanLost && aiSides.Count == 1 ? aiSides[0].Select(m => m.Key).ToHashSet() : new HashSet<int>();
		}

		private static async Task<Dictionary<int, MatchdataMemberModel>> LoadMembersBySlot(AppDbContext db, long matchId, CancellationToken cancellationToken = default)
		{
			var players = await db.MatchPlayers.AsNoTracking()
				.Where(p => p.MatchId == matchId)
				.ToListAsync(cancellationToken);

			return players.ToDictionary(p => (int)p.Slot, ToMemberModel);
		}

		public static async Task DetermineLobbyWinnerIfNotPresent(
			AppDbContext db,
			GenOnlineService.Lobby lobby,
			CancellationToken cancellationToken = default)
		{
			if (lobby == null || lobby.MatchID == 0)
				return;

			try
			{
				Dictionary<int, MatchdataMemberModel> members = await LoadMembersBySlot(db, (long)lobby.MatchID, cancellationToken);
				if (members.Count == 0)
					return;

				// A confirmed desync is a No Result: every non-observer loses, which the external leaderboard reads as such
				if (IsConfirmedDesync(members))
				{
					foreach (var kv in members)
					{
						if (kv.Value.side == Constants.OBSERVER_SIDE_VALUE)
							continue;

						await UpdateMatchHistorySetWinFlag(db, lobby.MatchID, kv.Key, false, cancellationToken);
					}
					return;
				}

				foreach (var kv in members.Where(m => m.Value.desynced && m.Value.side != Constants.OBSERVER_SIDE_VALUE))
					s_log.LogWarning("Match {MatchId}: unconfirmed desync report from slot={Slot} user={UserId}, deciding the winner normally",
						lobby.MatchID, kv.Key, kv.Value.user_id);

				Dictionary<int, List<int>> winGroups = new();
				foreach (var kv in members)
				{
					var model = kv.Value;
					if (model.side == Constants.OBSERVER_SIDE_VALUE || !model.won)
						continue;

					int groupKey = model.team != -1 ? model.team : -1000 - kv.Key;
					if (!winGroups.TryGetValue(groupKey, out var slotList))
					{
						slotList = new List<int>();
						winGroups[groupKey] = slotList;
					}
					slotList.Add(kv.Key);
				}

				// A unique largest winner group wins; ties or no winner groups fall back to abandon timestamps
				int? conclusiveWinningTeam = null;
				int conclusiveWinningSlot = -1;
				if (winGroups.Count > 0)
				{
					int maxCount = winGroups.Values.Max(g => g.Count);
					var topGroups = winGroups.Where(g => g.Value.Count == maxCount).ToList();
					if (topGroups.Count == 1)
					{
						var winningGroup = topGroups[0];
						int teamKey = winningGroup.Key;
						if (teamKey > -1000)
						{
							conclusiveWinningTeam = teamKey;
						}
						else
						{
							conclusiveWinningSlot = winningGroup.Value[0];
						}
					}
				}

				// 6. If conclusively determined, propagate the win to the team 
				//    and explicitly award a loss to everyone else.
				if (conclusiveWinningTeam != null || conclusiveWinningSlot != -1)
				{
					foreach (var kv in members)
					{
						bool isWinner = conclusiveWinningTeam != null
							? kv.Value.team == conclusiveWinningTeam.Value
							: kv.Key == conclusiveWinningSlot;

						await UpdateMatchHistorySetWinFlag(db, lobby.MatchID, kv.Key, isWinner, cancellationToken);
					}

					return;
				}

				// Against AI, who left last says nothing: see WinnersAgainstAi
				if (WinnersAgainstAi(members, lobby.ReportedOutcomes) is IReadOnlySet<int> aiWinners)
				{
					s_log.LogInformation("Match {MatchId} lobby {LobbyId}: no human reported a win in a match with AI, winning slots=[{WinningSlots}]",
						lobby.MatchID, lobby.LobbyID, String.Join(",", aiWinners.Order()));
					foreach (var kv in members)
					{
						if (kv.Value.side == Constants.OBSERVER_SIDE_VALUE)
							continue;

						await UpdateMatchHistorySetWinFlag(db, lobby.MatchID, kv.Key, aiWinners.Contains(kv.Key), cancellationToken);
					}
					return;
				}

				s_log.LogInformation("Match {MatchId} lobby {LobbyId}: no winner in DB, falling back to abandon timestamps. IngameAbandon={IngameAbandonCount} MemberLeft={MemberLeftCount}",
					lobby.MatchID, lobby.LobbyID, lobby.TimePlayerAbandonedIngame.Count, lobby.TimeMemberLeft.Count);
				foreach (var _kv in lobby.TimePlayerAbandonedIngame)
					s_log.LogDebug("Match {MatchId}: IngameAbandon user={UserId} at={AbandonTime}", lobby.MatchID, _kv.Key, _kv.Value);
				foreach (var _kv in lobby.TimeMemberLeft)
					s_log.LogDebug("Match {MatchId}: MemberLeft user={UserId} at={LeftTime}", lobby.MatchID, _kv.Key, _kv.Value);

				// In a 1v1, anyone who reported a loss is dropped - see BuildFallbackCandidates
				string strRosterType = await db.Matches
					.Where(m => m.Id == (long)lobby.MatchID)
					.Select(m => m.RosterType)
					.FirstOrDefaultAsync(cancellationToken) ?? String.Empty;

				List<int> lstCandidateSlots = BuildFallbackCandidates(members, strRosterType, lobby.ReportedOutcomes);
				s_log.LogInformation("Match {MatchId}: rosterType={RosterType} reported={ReportedOutcomeCount} candidates=[{CandidateSlots}]",
					lobby.MatchID, strRosterType, lobby.ReportedOutcomes.Count, String.Join(",", lstCandidateSlots));

				DateTime latestLeave = DateTime.MinValue;
				MatchdataMemberModel? lastPlayerNullable = null;
				int lastSlot = -1;

				foreach (var kv in members)
				{
					var model = kv.Value;

					// Observers, AI/placeholder slots and players who conceded can never be "last to leave = winner"
					if (!lstCandidateSlots.Contains(kv.Key))
						continue;

					DateTime abandonTime = DateTime.MinValue;
					string abandonSource = "none";

					// Use the in-game abandon timestamp if available (most accurate).
					if (lobby.TimePlayerAbandonedIngame.TryGetValue(model.user_id, out DateTime ingameAbandon))
					{
						abandonTime = ingameAbandon;
						abandonSource = "IngameAbandon";
					}
					else if (lobby.TimeMemberLeft.TryGetValue(model.user_id, out DateTime leftAt) && leftAt > DateTime.UnixEpoch)
					{
						// Fall back to lobby-removal time only if we have no in-game abandon record.
						abandonTime = leftAt;
						abandonSource = "MemberLeft";
					}

					s_log.LogDebug("Match {MatchId}: slot={Slot} user={UserId} side={Side} team={Team} time={AbandonTime} src={AbandonSource}",
						lobby.MatchID, kv.Key, model.user_id, model.side, model.team, abandonTime, abandonSource);
					if (abandonTime > latestLeave)
					{
						latestLeave = abandonTime;
						lastPlayerNullable = model;
						lastSlot = kv.Key;
					}
				}

				// A cleanly exited player can have no timestamp; if conceding left exactly one candidate they win regardless
				if (lastPlayerNullable == null && lstCandidateSlots.Count == 1)
				{
					lastSlot = lstCandidateSlots[0];
					lastPlayerNullable = members[lastSlot];
					s_log.LogInformation("Match {MatchId}: sole remaining candidate slot={Slot} user={UserId} has no abandon timestamp, awarding anyway",
						lobby.MatchID, lastSlot, lastPlayerNullable.Value.user_id);
				}

				if (lastPlayerNullable == null)
				{
					s_log.LogWarning("Match {MatchId}: no valid abandon timestamps found, fully inconclusive, clearing won flags", lobby.MatchID);
					foreach (var kv in members)
					{
						if (kv.Value.side == Constants.OBSERVER_SIDE_VALUE)
							continue;

						await UpdateMatchHistorySetWinFlag(db, lobby.MatchID, kv.Key, false, cancellationToken);
					}
					return;
				}

				MatchdataMemberModel lastPlayer = lastPlayerNullable.Value;
				int winningTeam = lastPlayer.team;
				s_log.LogInformation("Match {MatchId}: winner selected, user={UserId} slot={Slot} team={Team} at={LeaveTime}",
					lobby.MatchID, lastPlayer.user_id, lastSlot, winningTeam, latestLeave);

				foreach (var kv in members)
				{
					var model = kv.Value;
					if (model.side == Constants.OBSERVER_SIDE_VALUE)
						continue;

					bool isWinner = model.user_id == lastPlayer.user_id ||
						(winningTeam != -1 && model.team == winningTeam);

					s_log.LogDebug("Match {MatchId}: marking slot={Slot} user={UserId} as {Result}",
						lobby.MatchID, kv.Key, model.user_id, isWinner ? "WINNER" : "loser");
					await UpdateMatchHistorySetWinFlag(db, lobby.MatchID, kv.Key, isWinner, cancellationToken);
				}
			}
			catch (Exception ex)
			{
				s_log.LogError(ex, "DetermineLobbyWinnerIfNotPresent failed");
				throw;
			}
		}

		public static async Task UpdateMatchHistorySetWinFlag(
			AppDbContext db,
			ulong matchId,
			int slotIndex,
			bool won,
			CancellationToken cancellationToken = default)
		{
			if (matchId == 0 || slotIndex < 0 || slotIndex >= SlotCount)
				return;

			try
			{
				string result = won ? MatchResults.Win : MatchResults.Loss;

				int updated = await db.MatchPlayers
					.Where(p => p.MatchId == (long)matchId && p.Slot == (short)slotIndex)
					.ExecuteUpdateAsync(s => s.SetProperty(p => p.Result, result), cancellationToken);

				if (updated != 1)
					throw new InvalidOperationException($"Match {matchId} slot {slotIndex} disappeared while its winner was being finalized.");
			}
			catch (Exception ex)
			{
				s_log.LogError(ex, "UpdateMatchHistorySetWinFlag failed");
				throw;
			}
		}



		public static async Task<MatchHistoryCollection> GetMatchesInRange(
	AppDbContext db, long startID, long endID)
		{
			MatchHistoryCollection collection = new();

			try
			{
				// Single query fetches metadata + all slot columns — no concurrent reader issue.
				var rows = await db.MatchHistory
					.Where(m => m.MatchId >= startID && m.MatchId <= endID && m.Finished)
					.Select(m => new
					{
						m.MatchId,
						m.Owner,
						m.Name,
						m.Finished,
						m.Started,
						m.TimeFinished,
						m.MapName,
						m.MapPath,
						m.MatchRosterType,
						m.LobbyType,
						m.MapOfficial,
						m.VanillaTeams,
						m.StartingCash,
						m.LimitSuperweapons,
						m.TrackStats,
						m.AllowObservers,
						m.MaxCamHeight,
						m.ExeCRC,
						m.IniCRC,
						m.MemberSlot0,
						m.MemberSlot1,
						m.MemberSlot2,
						m.MemberSlot3,
						m.MemberSlot4,
						m.MemberSlot5,
						m.MemberSlot6,
						m.MemberSlot7
					})
					.ToListAsync();

				foreach (var row in rows)
				{
					var entry = new MatchHistory_Entry(
						row.MatchId,
						row.Owner,
						row.Name,
						row.Finished,
						row.Started.ToString("O"),
						row.TimeFinished.ToString("O"),
						row.MapName,
						row.MapPath ?? string.Empty,
						row.MatchRosterType,
						row.LobbyType,
						row.MapOfficial,
						row.VanillaTeams,
						row.StartingCash,
						row.LimitSuperweapons,
						row.TrackStats,
						row.AllowObservers,
						row.MaxCamHeight,
						row.ExeCRC,
						row.IniCRC
					);

					AddMemberIfNotNull(entry, row.MemberSlot0);
					AddMemberIfNotNull(entry, row.MemberSlot1);
					AddMemberIfNotNull(entry, row.MemberSlot2);
					AddMemberIfNotNull(entry, row.MemberSlot3);
					AddMemberIfNotNull(entry, row.MemberSlot4);
					AddMemberIfNotNull(entry, row.MemberSlot5);
					AddMemberIfNotNull(entry, row.MemberSlot6);
					AddMemberIfNotNull(entry, row.MemberSlot7);

					collection.matches.Add(entry);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] GetMatchesInRange failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
			}

			return collection;
		}

		public static async Task<MatchHistoryCollection> GetMatchesSince(
	AppDbContext db, DateTime since, int maxLobbiesPerRequest)
		{
			MatchHistoryCollection collection = new();

			since = DateTime.SpecifyKind(since, DateTimeKind.Utc);

			try
			{
				// Single query fetches metadata + all slot columns — no concurrent reader issue.
				await foreach (var row in _getMatchesSince(db, since, maxLobbiesPerRequest))
				{
					var entry = new MatchHistory_Entry(
						row.MatchId,
						row.Owner,
						row.Name,
						row.Finished,
						row.Started.ToString("O"),
						row.TimeFinished.ToString("O"),
						row.MapName,
						row.MapPath ?? string.Empty,
						row.MatchRosterType,
						row.LobbyType,
						row.MapOfficial,
						row.VanillaTeams,
						row.StartingCash,
						row.LimitSuperweapons,
						row.TrackStats,
						row.AllowObservers,
						row.MaxCamHeight,
						row.ExeCRC,
						row.IniCRC
					);

					AddMemberIfNotNull(entry, row.MemberSlot0);
					AddMemberIfNotNull(entry, row.MemberSlot1);
					AddMemberIfNotNull(entry, row.MemberSlot2);
					AddMemberIfNotNull(entry, row.MemberSlot3);
					AddMemberIfNotNull(entry, row.MemberSlot4);
					AddMemberIfNotNull(entry, row.MemberSlot5);
					AddMemberIfNotNull(entry, row.MemberSlot6);
					AddMemberIfNotNull(entry, row.MemberSlot7);

					collection.matches.Add(entry);
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] GetMatchesSince failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
			}

			return collection;
		}

		private static void AddMemberIfNotNull(MatchHistory_Entry entry, string? json)
		{
			if (!string.IsNullOrEmpty(json))
			{
				var model = JsonSerializer.Deserialize<GenOnlineService.MatchdataMemberModel?>(json);
				if (model != null)
					entry.members.Add(model);
			}
		}



		public static async Task<long> GetHighestMatchID(AppDbContext db)
		{
			try
			{
				long? result = await _getHighestMatchId(db);
				return result ?? -1;
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] GetHighestMatchID failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
				return -1;
			}
		}

		// shortcut: 50 index rows per requested row is a guess, tune it once real data shows how rare the filters are
		public const int FeedScanBudgetPerRow = 50;

		private static MatchFeedKey KeyOf(MatchFeedRow row, MatchFeedSort sort) =>
			new MatchFeedKey(sort == MatchFeedSort.Id ? default : row.FinishedAt!.Value, row.Id);

		// The rows in index order up to take, and the filters left to check on them: one equality filter leads the global feed,
		// the first player leads a player feed, and the rest is checked in memory so a rare combination never scans unbounded
		internal static (IQueryable<MatchFeedRow> Rows, List<Func<MatchFeedRow, bool>> Residuals, int Take) BuildFeedQuery(AppDbContext db, MatchFeedQuery query)
		{
			MatchFeedFilter filter = query.Filter;
			bool byId = query.Sort == MatchFeedSort.Id;
			IQueryable<MatchFeedRow> rows;
			string? lead = null;

			if (filter.Players.Count > 0)
			{
				long first = filter.Players[0];
				IQueryable<MatchPlayer> players = db.MatchPlayers.AsNoTracking().Where(p => p.UserId == first);
				if (!byId)
				{
					players = players.Where(p => p.FinishedAt != null);
				}
				int? side = filter.Side;
				string? result = filter.Result;
				if (side != null)
				{
					players = players.Where(p => p.Side == side);
				}
				if (result != null)
				{
					players = players.Where(p => p.Result == result);
				}
				// A user holding two slots keeps only the lowest matching slot, so the match comes once
				players = players.Where(p => !db.MatchPlayers.Any(o => o.MatchId == p.MatchId && o.UserId == first && o.Slot < p.Slot
					&& (side == null || o.Side == side) && (result == null || o.Result == result)));
				foreach (long other in filter.Players.Skip(1))
				{
					players = players.Where(p => db.MatchPlayers.Any(o => o.MatchId == p.MatchId && o.UserId == other));
				}
				rows = players.Join(db.Matches.AsNoTracking().Where(m => m.FinishedAt != null), p => p.MatchId, m => m.Id, (p, m) => new MatchFeedRow
				{
					Id = p.MatchId,
					FinishedAt = p.FinishedAt,
					StartedAt = m.StartedAt,
					MapName = m.MapName,
					LobbyType = m.LobbyType,
					TrackStats = m.TrackStats,
					TeamSize = m.TeamSize,
					Desynced = m.Desynced,
					Game = m.Game
				});
			}
			else
			{
				IQueryable<Match> matches = db.Matches.AsNoTracking().Where(m => m.FinishedAt != null);
				if (filter.Map is string map)
				{
					lead = nameof(filter.Map);
					matches = matches.Where(m => m.MapName == map);
				}
				else if (filter.TeamSize is short teamSize)
				{
					lead = nameof(filter.TeamSize);
					matches = matches.Where(m => m.TeamSize == teamSize);
				}
				else if (filter.Type is ELobbyType type)
				{
					lead = nameof(filter.Type);
					matches = matches.Where(m => m.LobbyType == type);
				}
				else if (filter.Desync == true)
				{
					lead = nameof(filter.Desync);
					matches = matches.Where(m => m.Desynced);
				}
				else if (filter.Game is string game)
				{
					lead = nameof(filter.Game);
					matches = matches.Where(m => m.Game == game);
				}
				else if (filter.Rated is bool rated)
				{
					lead = nameof(filter.Rated);
					matches = matches.Where(m => m.TrackStats == rated);
				}
				rows = matches.Select(m => new MatchFeedRow
				{
					Id = m.Id,
					FinishedAt = m.FinishedAt,
					StartedAt = m.StartedAt,
					MapName = m.MapName,
					LobbyType = m.LobbyType,
					TrackStats = m.TrackStats,
					TeamSize = m.TeamSize,
					Desynced = m.Desynced,
					Game = m.Game
				});
			}

			if (filter.FinishedAfter is DateTime after)
			{
				rows = rows.Where(r => r.FinishedAt >= after);
			}
			if (filter.FinishedBefore is DateTime before)
			{
				rows = rows.Where(r => r.FinishedAt < before);
			}

			bool descending = query.Descending != query.Backward;
			if (query.Boundary is MatchFeedKey key)
			{
				long id = key.Id;
				DateTime finished = key.FinishedAt;
				if (byId)
				{
					rows = descending ? rows.Where(r => r.Id < id) : rows.Where(r => r.Id > id);
				}
				else
				{
					rows = descending
						? rows.Where(r => r.FinishedAt < finished || (r.FinishedAt == finished && r.Id < id))
						: rows.Where(r => r.FinishedAt > finished || (r.FinishedAt == finished && r.Id > id));
				}
			}
			if (byId)
			{
				rows = descending ? rows.OrderByDescending(r => r.Id) : rows.OrderBy(r => r.Id);
			}
			else
			{
				rows = descending ? rows.OrderByDescending(r => r.FinishedAt).ThenByDescending(r => r.Id) : rows.OrderBy(r => r.FinishedAt).ThenBy(r => r.Id);
			}

			List<Func<MatchFeedRow, bool>> residuals = new();
			// MySQL collations compare case and accent insensitive, so the map always checks again as exact ordinal text
			if (filter.Map is string residualMap)
			{
				residuals.Add(r => String.Equals(r.MapName, residualMap, StringComparison.Ordinal));
			}
			if (filter.TeamSize is short residualTeamSize && lead != nameof(filter.TeamSize))
			{
				residuals.Add(r => r.TeamSize == residualTeamSize);
			}
			if (filter.Type is ELobbyType residualType && lead != nameof(filter.Type))
			{
				residuals.Add(r => r.LobbyType == residualType);
			}
			if (filter.Desync is bool desync && lead != nameof(filter.Desync))
			{
				residuals.Add(r => r.Desynced == desync);
			}
			if (filter.Game is string residualGame && lead != nameof(filter.Game))
			{
				residuals.Add(r => r.Game == residualGame);
			}
			if (filter.Rated is bool residualRated && lead != nameof(filter.Rated))
			{
				residuals.Add(r => r.TrackStats == residualRated);
			}
			if (filter.DurationMin is int minimum)
			{
				residuals.Add(r => DurationOf(r) >= minimum);
			}
			if (filter.DurationMax is int maximum)
			{
				residuals.Add(r => DurationOf(r) <= maximum);
			}

			int take = residuals.Count == 0 ? query.PerPage + 1 : query.PerPage * FeedScanBudgetPerRow;
			return (rows.Take(take), residuals, take);
		}

		// The same whole seconds as the staff match list shows
		private static long DurationOf(MatchFeedRow row) => (long)(row.FinishedAt!.Value - row.StartedAt).TotalSeconds;

		public static async Task FinalizeAndScheduleExternalPublication(
			AppDbContext db,
			GenOnlineService.Lobby lobby,
			CancellationToken cancellationToken = default)
		{
			if (lobby.MatchID == 0)
				return;

			bool hasAi = await db.Matches.AsNoTracking().Where(m => m.Id == (long)lobby.MatchID).Select(m => m.HasAi).FirstOrDefaultAsync(cancellationToken);
			bool external = PublishesExternally(lobby.Game, hasAi);
			bool finishedNow;
			// MariaDB snapshot isolation refuses even an upsert of a stats row another finishing match committed after this snapshot, read committed does not
			await using (var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, cancellationToken))
			{
				finishedNow = await FinishMatch(db, (long)lobby.MatchID, cancellationToken);
				await DetermineLobbyWinnerIfNotPresent(db, lobby, cancellationToken);
				// Only the call that finishes the match counts it, and a rolled back finish counts again on the retry
				if (finishedNow)
				{
					await UserStats.AddMatchStats(db, (long)lobby.MatchID, cancellationToken);
				}
				if (external)
				{
					await ScheduleExternalPublication(db, lobby.MatchID, cancellationToken);
				}

				await transaction.CommitAsync(cancellationToken);
			}

			// Only the call that finished the match rates it, so a repeated call never counts it twice
			if (RatesLocally(lobby.Game, hasAi) && finishedNow)
			{
				await UpdateLeaderboardAndElo(db, lobby);
			}
		}

		// The external leaderboard does not take a game yet, so Generals is rated here and never published. A match with an
		// AI goes to neither: it says nothing about how its players rank against each other
		public static bool PublishesExternally(string game, bool hasAi) => !hasAi && game != ClientGames.Generals;

		public static bool RatesLocally(string game, bool hasAi) => !hasAi && game == ClientGames.Generals;

		// True when this call finished the match
		internal static async Task<bool> FinishMatch(
			AppDbContext db,
			long matchID,
			CancellationToken cancellationToken)
		{
			if (matchID == 0)
				return false;

			// Whole microseconds, the precision both providers store, so a page cursor equals the stored value
			DateTime now = DateTime.UtcNow;
			now = now.AddTicks(-(now.Ticks % 10));

			List<MatchPlayer> players = await db.MatchPlayers.AsNoTracking().Where(p => p.MatchId == matchID).ToListAsync(cancellationToken);
			short? teamSize = TeamSizeOf(players);
			bool desynced = players.Any(p => ReadDetails(p.Details).desynced);

			int finished = await db.Matches
				.Where(m => m.Id == matchID && m.FinishedAt == null)
				.ExecuteUpdateAsync(s => s
					.SetProperty(m => m.FinishedAt, now)
					.SetProperty(m => m.TeamSize, teamSize)
					.SetProperty(m => m.Desynced, m => m.Desynced || desynced), cancellationToken);
			if (finished == 1)
			{
				await db.MatchPlayers
					.Where(p => p.MatchId == matchID)
					.ExecuteUpdateAsync(s => s.SetProperty(p => p.FinishedAt, now), cancellationToken);
			}

			bool matchExists = await db.Matches
				.AnyAsync(m => m.Id == matchID && m.FinishedAt != null, cancellationToken);

			if (!matchExists)
				throw new InvalidOperationException($"Finished match {matchID} was not found.");
			return finished == 1;
		}

		private static async Task ScheduleExternalPublication(
			AppDbContext db,
			ulong matchId,
			CancellationToken cancellationToken)
		{
			// an environment without the external leaderboards keeps no backlog to publish later
			if (matchId == 0 || !GenOnlineService.ExternalLeaderboardsClient.IsConfigured())
				return;

			bool exists = await db.MatchPublications.AnyAsync(p => p.MatchId == (long)matchId, cancellationToken);
			if (!exists)
			{
				db.MatchPublications.Add(new MatchPublication
				{
					MatchId = (long)matchId,
					NextAttemptAt = DateTime.UtcNow
				});
				await db.SaveChangesAsync(cancellationToken);
				db.ChangeTracker.Clear();
			}

			bool publicationIsDurable = await db.Matches.AnyAsync(
				m => m.Id == (long)matchId && m.FinishedAt != null,
				cancellationToken);
			publicationIsDurable &= await db.MatchPublications.AnyAsync(
				p => p.MatchId == (long)matchId,
				cancellationToken);

			if (!publicationIsDurable)
				throw new InvalidOperationException($"Match {matchId} could not be scheduled for external publication.");
		}

		public static async Task<List<ExternalPublicationWorkItem>> GetPendingExternalPublications(
			AppDbContext db,
			DateTime utcNow,
			int maxCount,
			CancellationToken cancellationToken)
		{
			List<MatchPublication> pending = await db.MatchPublications
				.Where(p => p.PublishedAt == null && p.NextAttemptAt != null && p.NextAttemptAt <= utcNow)
				.OrderBy(p => p.NextAttemptAt)
				.ThenBy(p => p.MatchId)
				.Take(maxCount)
				.ToListAsync(cancellationToken);

			return pending
				.Select(item => new ExternalPublicationWorkItem(item.MatchId, item.Attempts + 1))
				.ToList();
		}

		// Takes the attempt for one service instance: it moves the next attempt past the lease, so another instance that read the
		// same pending row finds it taken. A lease that runs out without a result lets the next attempt start.
		public static async Task<bool> ClaimExternalPublication(
			AppDbContext db,
			ExternalPublicationWorkItem item,
			DateTime utcNow,
			TimeSpan lease,
			CancellationToken cancellationToken)
		{
			DateTime leaseEnd = utcNow + lease;
			int previousAttempts = item.Attempt - 1;
			int updated = await db.MatchPublications
				.Where(p => p.MatchId == item.MatchId && p.PublishedAt == null && p.Attempts == previousAttempts && p.NextAttemptAt != null && p.NextAttemptAt <= utcNow)
				.ExecuteUpdateAsync(s => s
					.SetProperty(p => p.NextAttemptAt, leaseEnd)
					.SetProperty(p => p.Attempts, item.Attempt), cancellationToken);
			return updated == 1;
		}

		public static async Task<DateTime?> GetOldestUnpublishedMatchTime(
			AppDbContext db,
			CancellationToken cancellationToken)
		{
			return await (
				from publication in db.MatchPublications.AsNoTracking()
				join match in db.Matches.AsNoTracking() on publication.MatchId equals match.Id
				where publication.PublishedAt == null && match.FinishedAt != null
				select match.FinishedAt)
				.MinAsync(cancellationToken);
		}

		public static async Task MarkExternalPublicationSucceeded(
			AppDbContext db,
			ulong matchId,
			int attempt,
			CancellationToken cancellationToken)
		{
			if (matchId == 0)
				throw new ArgumentOutOfRangeException(nameof(matchId));

			int updated = await db.MatchPublications
				.Where(p => p.MatchId == (long)matchId && p.PublishedAt == null)
				.ExecuteUpdateAsync(s => s
					.SetProperty(p => p.PublishedAt, DateTime.UtcNow)
					.SetProperty(p => p.NextAttemptAt, (DateTime?)null)
					.SetProperty(p => p.Attempts, attempt)
					.SetProperty(p => p.LastError, (string?)null), cancellationToken);

			if (updated != 1)
				throw new InvalidOperationException($"Match {matchId} could not be acknowledged after external publication.");
		}

		public static async Task MarkExternalPublicationFailed(
			AppDbContext db,
			ulong matchId,
			int attempt,
			DateTime? nextAttemptAt,
			string? errorMessage,
			CancellationToken cancellationToken)
		{
			if (matchId == 0)
				throw new ArgumentOutOfRangeException(nameof(matchId));

			string? truncatedError = errorMessage;
			if (!string.IsNullOrEmpty(truncatedError) && truncatedError.Length > 512)
				truncatedError = truncatedError[..512];

			int updated = await db.MatchPublications
				.Where(p => p.MatchId == (long)matchId && p.PublishedAt == null)
				.ExecuteUpdateAsync(s => s
					.SetProperty(p => p.NextAttemptAt, nextAttemptAt)
					.SetProperty(p => p.Attempts, attempt)
					.SetProperty(p => p.LastError, truncatedError), cancellationToken);

			if (updated != 1)
				throw new InvalidOperationException($"Match {matchId} could not be rescheduled after publication failure.");
		}

		internal static async Task<MatchHistory_Entry?> LoadMatchHistoryEntryAsync(
			AppDbContext db,
			long matchId,
			CancellationToken cancellationToken = default)
		{
			var row = await db.MatchHistory.FirstOrDefaultAsync(m => m.MatchId == matchId, cancellationToken);
			if (row == null)
				return null;

			var entry = new MatchHistory_Entry(
				row.MatchId,
				row.Owner,
				row.Name,
				row.Finished,
				row.Started.ToString("O"),
				row.TimeFinished.ToString("O"),
				row.MapName,
				row.MapPath ?? string.Empty,
				row.MatchRosterType,
				row.LobbyType,
				row.MapOfficial,
				row.VanillaTeams,
				row.StartingCash,
				row.LimitSuperweapons,
				row.TrackStats,
				row.AllowObservers,
				row.MaxCamHeight,
				row.ExeCRC,
				row.IniCRC
			);

			AddMemberIfNotNull(entry, row.MemberSlot0);
			AddMemberIfNotNull(entry, row.MemberSlot1);
			AddMemberIfNotNull(entry, row.MemberSlot2);
			AddMemberIfNotNull(entry, row.MemberSlot3);
			AddMemberIfNotNull(entry, row.MemberSlot4);
			AddMemberIfNotNull(entry, row.MemberSlot5);
			AddMemberIfNotNull(entry, row.MemberSlot6);
			AddMemberIfNotNull(entry, row.MemberSlot7);

			return entry;
		}

		// METADATA
		private static Action<Microsoft.EntityFrameworkCore.Query.UpdateSettersBuilder<MatchHistoryEntry>>
	BuildSlotSetter(int slotIndex, string updatedJson)
		{
			return slotIndex switch
			{
				0 => s => s.SetProperty(m => m.MemberSlot0, updatedJson),
				1 => s => s.SetProperty(m => m.MemberSlot1, updatedJson),
				2 => s => s.SetProperty(m => m.MemberSlot2, updatedJson),
				3 => s => s.SetProperty(m => m.MemberSlot3, updatedJson),
				4 => s => s.SetProperty(m => m.MemberSlot4, updatedJson),
				5 => s => s.SetProperty(m => m.MemberSlot5, updatedJson),
				6 => s => s.SetProperty(m => m.MemberSlot6, updatedJson),
				7 => s => s.SetProperty(m => m.MemberSlot7, updatedJson),
				_ => throw new ArgumentOutOfRangeException(nameof(slotIndex))
			};
		}


		public static async Task AttachMatchHistoryMetadata(
	AppDbContext db,
	ulong matchId,
	int slotIndex,
	string fileName,
	EMetadataFileType fileType)
		{
			if (matchId == 0 || slotIndex < 0 || slotIndex > 7)
				return;

			// 1. Load JSON for this slot
			string? json = await _getMemberSlot(db, (long)matchId, slotIndex);
			if (string.IsNullOrEmpty(json))
				return;

			// 2. Deserialize
			MatchdataMemberModel? modelN = JsonSerializer.Deserialize<MatchdataMemberModel?>(json);
			if (modelN == null)
				return;

			MatchdataMemberModel model = modelN.Value;

			// 3. Ensure metadata list exists
			model.metadata ??= new List<MemberMetadataModel>();

			// 4. Append metadata entry
			model.metadata.Add(new MemberMetadataModel
			{
				file_name = fileName,
				file_type = (EMetadataFileType)fileType
			});

			// 5. Serialize back
			string updatedJson = JsonSerializer.Serialize(model);

			// 6. Build setter expression
			var setter = BuildSlotSetter(slotIndex, updatedJson);

			// 7. Execute update (single SQL UPDATE)
			await db.MatchHistory
				.Where(m => m.MatchId == (long)matchId)
				.ExecuteUpdateAsync(setter);
		}

		public static async Task AttachMatchHistoryMetadata(
			AppDbContext db,
			ulong matchId,
			int slotIndex,
			string fileName,
			string fileKey,
			EMetadataFileType fileType,
			DateTime expiresAt)
		{
			if (matchId == 0 || slotIndex < 0 || slotIndex >= SlotCount)
				return;

			try
			{
				MatchPlayer? player = await GetPlayer(db, (long)matchId, slotIndex);
				if (player == null)
					return;

				MatchPlayerDetails details = ReadDetails(player.Details);
				details.metadata ??= new List<MemberMetadataModel>();

				details.metadata.RemoveAll(entry => entry.file_name == fileName && entry.file_type == fileType);
				details.metadata.Add(new MemberMetadataModel
				{
					file_name = fileName,
					file_key = fileKey,
					file_status = EMetadataFileStatus.FILE_STATUS_ISSUED,
					file_expires_at = expiresAt,
					file_type = fileType
				});

				player.Details = WriteDetails(details);
				await db.SaveChangesAsync();
			}
			finally
			{
				db.ChangeTracker.Clear();
			}
		}

		public static async Task<MemberMetadataModel?> GetFile(AppDbContext db, long matchId, int slotIndex, string fileKey, CancellationToken cancellationToken = default)
		{
			MatchPlayer? player = await db.MatchPlayers.AsNoTracking().FirstOrDefaultAsync(p => p.MatchId == matchId && p.Slot == (short)slotIndex, cancellationToken);
			if (player == null)
				return null;

			List<MemberMetadataModel>? files = ReadDetails(player.Details).metadata;
			if (files == null)
				return null;

			foreach (MemberMetadataModel file in files)
			{
				if (file.file_key == fileKey)
					return file;
			}
			return null;
		}

		public static async Task SetFile(AppDbContext db, long matchId, int slotIndex, MemberMetadataModel updated, CancellationToken cancellationToken = default)
		{
			try
			{
				MatchPlayer? player = await GetPlayer(db, matchId, slotIndex, cancellationToken);
				if (player == null)
					return;

				MatchPlayerDetails details = ReadDetails(player.Details);
				int index = details.metadata?.FindIndex(file => file.file_key == updated.file_key) ?? -1;
				if (index < 0)
					return;

				details.metadata![index] = updated;
				player.Details = WriteDetails(details);
				await db.SaveChangesAsync(cancellationToken);
			}
			finally
			{
				db.ChangeTracker.Clear();
			}
		}

		// Only a stored load screen counts, an issued one may never arrive and every issue has its own name
		internal static bool LoadScreenUploaded(MatchPlayerDetails details)
		{
			return (details.metadata ?? new List<MemberMetadataModel>()).Any(file => file.file_type == EMetadataFileType.FILE_TYPE_SCREENSHOT
				&& file.file_status == EMetadataFileStatus.FILE_STATUS_UPLOADED
				&& file.file_name != null && file.file_name.Contains("_loadscreen_", StringComparison.Ordinal));
		}

		public static async Task<bool> IsLoadScreenUploaded(AppDbContext db, long matchId, int slotIndex, CancellationToken cancellationToken = default)
		{
			MatchPlayer? player = await db.MatchPlayers.AsNoTracking().FirstOrDefaultAsync(p => p.MatchId == matchId && p.Slot == (short)slotIndex, cancellationToken);
			return player != null && LoadScreenUploaded(ReadDetails(player.Details));
		}

		// A failure report can come from an upload that reached the storage anyway, so failed files are checked like waiting ones
		internal static IEnumerable<MemberMetadataModel> FilesToCheck(MatchPlayerDetails details)
		{
			return (details.metadata ?? new List<MemberMetadataModel>()).Where(file => file.file_key != null
				&& (file.file_status == EMetadataFileStatus.FILE_STATUS_ISSUED || file.file_status == EMetadataFileStatus.FILE_STATUS_FAILED));
		}

		public static async Task<List<(long MatchId, int Slot, MemberMetadataModel File)>> ListFilesToCheck(AppDbContext db, DateTime startedAfter, CancellationToken cancellationToken = default)
		{
			var found = new List<(long, int, MemberMetadataModel)>();
			var players = await db.MatchPlayers.AsNoTracking()
				// Details is jsonb on PostgreSQL, which has no LIKE and reformats the text, so the file status is checked after reading
				.Where(p => p.Details != null)
				.Join(db.Matches.AsNoTracking().Where(m => m.StartedAt > startedAfter), p => p.MatchId, m => m.Id, (p, m) => new { p.MatchId, p.Slot, p.Details })
				.ToListAsync(cancellationToken);
			foreach (var player in players)
			{
				foreach (MemberMetadataModel file in FilesToCheck(ReadDetails(player.Details)))
				{
					found.Add((player.MatchId, player.Slot, file));
				}
			}
			return found;
		}

		public static async Task UpdateLeaderboardAndElo(AppDbContext db, GenOnlineService.Lobby lobby)
		{
			if (lobby.LobbyType != ELobbyType.QuickMatch)
				return;

			try
			{
				var members = (await LoadMembersBySlot(db, (long)lobby.MatchID)).Values
					.Where(m => m.side != Constants.OBSERVER_SIDE_VALUE && m.user_id > 0)
					.ToList();

				if (members.Count == 0)
					return;

				string game = ClientGames.RatedOf(lobby.Game);
				await UpdateCurrentEloAsync(db, game, members);
				await UpdatePeriodEloAndLeaderboardsAsync(db, game, members, lobby.TimeCreated.ToUniversalTime());
			}
			catch (Exception ex)
			{
				s_log.LogError(ex, "UpdateLeaderboardAndElo failed");
			}
		}

		private static async Task UpdateCurrentEloAsync(AppDbContext db, string game, List<MatchdataMemberModel> members)
		{
			var userIds = members.Select(m => (long)m.user_id).ToList();
			var dictElo = await Database.Users.GetBulkELOData(db, userIds, game);

			// --- ELO pairwise loop (ref-safe) ---
			foreach (var a in members)
			{
				foreach (var b in members)
				{
					if (a.user_id == b.user_id)
						continue;

					if (b.team == a.team && a.team != -1)
						continue;

					if (a.user_id >= b.user_id)
						continue;

					EloData A = dictElo[a.user_id];
					EloData B = dictElo[b.user_id];
					Elo.ApplyResult(ref A, ref B, a.won ? MatchResult.PlayerAWins : MatchResult.PlayerBWins);
				}
			}

			// --- Increment matches (still ref-safe) ---
			foreach (var m in members)
			{
				dictElo[m.user_id].NumMatches++;
			}

			// The session stats hold the Zero Hour rating of the external leaderboard, so a local rating leaves them alone
			foreach (var pair in dictElo)
			{
				await Database.Users.SaveELOData(db, pair.Key, game, pair.Value);
			}
		}

		private static async Task UpdatePeriodEloAndLeaderboardsAsync(AppDbContext db, string game, List<MatchdataMemberModel> members, DateTime matchTimeUtc)
		{
			var userIds = members.Select(m => (long)m.user_id).ToList();
			var bulk = await Database.Leaderboards.GetBulkLeaderboardData(db, game, userIds, matchTimeUtc);

			var daily = new Dictionary<long, EloData>();
			var monthly = new Dictionary<long, EloData>();
			var yearly = new Dictionary<long, EloData>();

			// Initialize from DB
			foreach (var m in members)
			{
				var lb = bulk[m.user_id];
				daily[m.user_id] = new EloData(lb.daily, lb.daily_matches);
				monthly[m.user_id] = new EloData(lb.monthly, lb.monthly_matches);
				yearly[m.user_id] = new EloData(lb.yearly, lb.yearly_matches);
			}

			// --- Pairwise ELO (ref-safe) ---
			foreach (var a in members)
			{
				foreach (var b in members)
				{
					if (a.user_id == b.user_id)
						continue;

					if (b.team == a.team && a.team != -1)
						continue;

					if (a.user_id >= b.user_id)
						continue;

					MatchResult result = a.won ? MatchResult.PlayerAWins : MatchResult.PlayerBWins;

					foreach (var period in new[] { daily, monthly, yearly })
					{
						EloData A = period[a.user_id];
						EloData B = period[b.user_id];
						Elo.ApplyResult(ref A, ref B, result);
					}
				}
			}

			DateOnly day = LeaderboardPeriods.DayStart(matchTimeUtc);
			DateOnly month = LeaderboardPeriods.MonthStart(matchTimeUtc);
			DateOnly year = LeaderboardPeriods.YearStart(matchTimeUtc);

			foreach (var m in members)
			{
				long userId = m.user_id;
				int wins = m.won ? 1 : 0;
				int losses = m.won ? 0 : 1;

				foreach (var (period, start, points) in new[]
				{
					(LeaderboardPeriods.Day, day, daily[userId].Rating),
					(LeaderboardPeriods.Month, month, monthly[userId].Rating),
					(LeaderboardPeriods.Year, year, yearly[userId].Rating)
				})
				{
					await db.LeaderboardEntries
						.Where(x => x.Game == game && x.UserId == userId && x.Period == period && x.PeriodStart == start)
						.ExecuteUpdateAsync(s => s
							.SetProperty(x => x.Points, points)
							.SetProperty(x => x.Wins, x => x.Wins + wins)
							.SetProperty(x => x.Losses, x => x.Losses + losses));
				}
			}
		}
	}

	public static class FactionStats
	{
		private static readonly ILogger s_log = AppLog.For(typeof(FactionStats));

		public const int FirstSide = 2;

		private static IReadOnlyDictionary<string, FactionStatsStructure> s_current = new Dictionary<string, FactionStatsStructure>();

		public static FactionStatsStructure Current(string game) => Volatile.Read(ref s_current).GetValueOrDefault(game) ?? new FactionStatsStructure();

		private static IReadOnlyDictionary<string, int> s_matchesToday = new Dictionary<string, int>();

		// As of the last refresh, so a request never counts
		public static int MatchesToday(string game) => Volatile.Read(ref s_matchesToday).GetValueOrDefault(game);

		public static async Task Refresh(AppDbContext db, DateTime utcNow, CancellationToken cancellationToken = default)
		{
			try
			{
				Dictionary<string, FactionStatsStructure> byGame = new();
				Dictionary<string, int> matchesToday = new();
				foreach (string game in ClientGames.Rated)
				{
					byGame[game] = await Compute(db, utcNow, game, cancellationToken);
					matchesToday[game] = await CountToday(db, utcNow, game, cancellationToken);
				}
				Volatile.Write(ref s_current, byGame);
				Volatile.Write(ref s_matchesToday, matchesToday);
			}
			catch (Exception ex)
			{
				s_log.LogError(ex, "FactionStats.Refresh failed");
				throw;
			}
		}

		// Every recorded match that finished since 00:00 UTC, the ones with AI included; counted on ix_matches_game_finished
		public static Task<int> CountToday(AppDbContext db, DateTime utcNow, string game, CancellationToken cancellationToken = default)
		{
			DateTime dayStart = DateTime.SpecifyKind(utcNow.Date, DateTimeKind.Utc);
			bool zeroHour = game == ClientGames.ZeroHour;
			return db.Matches.AsNoTracking().CountAsync(match => match.FinishedAt != null && match.FinishedAt >= dayStart
				&& (match.Game == game || (zeroHour && match.Game == null)), cancellationToken);
		}

		// A match stored before its game was recorded counts as Zero Hour, the only game then
		public static async Task<FactionStatsStructure> Compute(AppDbContext db, DateTime utcNow, string game, CancellationToken cancellationToken = default)
		{
			DateTime dayStart = DateTime.SpecifyKind(utcNow.Date, DateTimeKind.Utc);
			int lastSide = FirstSide + FactionStatsStructure.numSides - 1;
			bool zeroHour = game == ClientGames.ZeroHour;

			var rows = await (
				from player in db.MatchPlayers.AsNoTracking()
				join match in db.Matches.AsNoTracking() on player.MatchId equals match.Id
				where match.FinishedAt != null && match.FinishedAt >= dayStart && !match.HasAi
					&& (match.Game == game || (zeroHour && match.Game == null))
					&& player.UserId != null && player.Result != null
					&& player.Side >= FirstSide && player.Side <= lastSide
				group player by player.Side into bySide
				select new
				{
					Side = bySide.Key!.Value,
					Matches = bySide.Count(),
					Wins = bySide.Count(p => p.Result == MatchResults.Win)
				})
				.ToListAsync(cancellationToken);

			var stats = new FactionStatsStructure();
			foreach (var row in rows)
			{
				stats.matches[row.Side - FirstSide] = row.Matches;
				stats.wins[row.Side - FirstSide] = row.Wins;
			}

			return stats;
		}
	}
}
