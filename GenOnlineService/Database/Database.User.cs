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
using GenOnlineService.Names;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public class UserDevice
{
	public Int64 UserID { get; set; }

	public string HWID_0 { get; set; } = String.Empty;
	public string HWID_1 { get; set; } = String.Empty;
	public string HWID_2 { get; set; } = String.Empty;
	public string HWID_3 { get; set; } = String.Empty;
	public string HWID_4 { get; set; } = String.Empty;
	public string HWID_5 { get; set; } = String.Empty;

	public string IPAddress { get; set; } = String.Empty;
}

// Account states: blocked refuses every sign-in, deactivated is closed by its owner or an operator
public static class UserStates
{
	public const string Active = "active";
	public const string Blocked = "blocked";
	public const string Deactivated = "deactivated";
}

public static class IdentityProviders
{
	public const string Steam = "steam";
	public const string Discord = "discord";
	public const string Google = "google";
	public const string GameReplays = "gamereplays";
}

public static class NameNormalizer
{
}

// identity columns follow ASP.NET Core Identity so identity work can map onto them
public class User
{
	public const int UsernameMaxLength = 32;
	public const int EmailMaxLength = 254;

	public Int64 ID { get; set; }
	public EAccountType AccountType { get; set; } = EAccountType.Unknown;


	public string? DisplayName { get; set; } = "";
	public DateTime LastLogin { get; set; } = DateTime.UnixEpoch;
	public string? LastIPAddress { get; set; } = String.Empty;

	// Gameplay Favorites
	public int FavoriteColor { get; set; } = -1;
	public int FavoriteSide { get; set; } = -1;

	// User Permissions
	public bool IsAdmin { get; set; } = false;
	public bool IsBanned { get; set; } = false;

	// Bans
	public string? BanReason { get; set; } = String.Empty;
	public string? BannedBy { get; set; } = String.Empty;
	public string? BanVerifiedBy { get; set; } = String.Empty;
	public string? BanAliases { get; set; } = String.Empty;
	public string Username { get; set; } = String.Empty;
	public string UsernameNormalized { get; set; } = String.Empty;

	// The display name is not unique; the 4-digit tag makes Name#tag unique (DisplayNames)
	public int NameTag { get; set; }

	// The plugin's look-alike key of Username (NameKey.Of), unique with NameTag. AppDbContext writes it on every save.
	public string NameKey { get; set; } = String.Empty;
	public string? Email { get; set; }
	public string? EmailNormalized { get; set; }
	public DateTime? EmailConfirmedAt { get; set; }

	public string? PasswordHash { get; set; }

	public string SecurityStamp { get; set; } = Guid.NewGuid().ToString("N");
	// The TOTP key, encrypted with Data Protection; null without an authenticator app
	public string? AuthenticatorKey { get; set; }
	public string State { get; set; } = UserStates.Active;
	public bool TwoFactorEnabled { get; set; }
	public DateTime? LockoutEndAt { get; set; }
	public int FailedSignInCount { get; set; }
	public DateTime CreatedAt { get; set; } = DateTime.UnixEpoch;
	public DateTime UpdatedAt { get; set; } = DateTime.UnixEpoch;
	public DateTime? LastSignInAt { get; set; }
	public DateTime? RenamedAt { get; set; }

	// When the player was asked to choose a name (a provider sign-up, or staff reset an inappropriate one); null once chosen
	public DateTime? NameRequiredAt { get; set; }
}

public class UserUsernameHistory
{
	public Int64 ID { get; set; }
	public Int64 UserID { get; set; }
	public string Username { get; set; } = String.Empty;

	public int? NameTag { get; set; }
	public DateTime ChangedAt { get; set; } = DateTime.UnixEpoch;

	public string ChangedBy { get; set; } = String.Empty;
}

public class UserIdentity
{
	public Int64 ID { get; set; }
	public Int64 UserID { get; set; }
	public string Provider { get; set; } = String.Empty;
	public string ExternUid { get; set; } = String.Empty;
	public DateTime CreatedAt { get; set; } = DateTime.UnixEpoch;
	public DateTime? LastUsedAt { get; set; }
}

public class UserLobbyPreferences
{
	public int favorite_color = -1;
	public int favorite_side = -1;
	public string favorite_map = String.Empty;
	public int favorite_starting_money = -1;
	public bool favorite_limit_superweapons = false;
}

public sealed class UserBanStatus
{
	public bool IsBanned { get; set; }
	public string BanReason { get; set; } = String.Empty;
}

public class UserDevicesConfiguration : IEntityTypeConfiguration<UserDevice>
{
	public void Configure(EntityTypeBuilder<UserDevice> builder)
	{
		builder.ToTable("user_devices");

		// prim key
		builder.HasKey(e => new { e.UserID, e.HWID_0, e.HWID_1, e.HWID_2, e.IPAddress});

		builder.Property(e => e.UserID).HasColumnName("user_id");
		builder.Property(e => e.HWID_0).HasColumnName("hwid_0").HasColumnType("varchar(128)");
		builder.Property(e => e.HWID_1).HasColumnName("hwid_1").HasColumnType("varchar(128)");
		builder.Property(e => e.HWID_2).HasColumnName("hwid_2").HasColumnType("varchar(128)");
		builder.Property(e => e.HWID_3).HasColumnName("hwid_3").HasColumnType("varchar(50)");
		builder.Property(e => e.HWID_4).HasColumnName("hwid_4").HasColumnType("varchar(50)");
		builder.Property(e => e.HWID_5).HasColumnName("hwid_5").HasColumnType("varchar(50)");
		builder.Property(e => e.IPAddress).HasColumnName("ip_addr").HasColumnType("varchar(45)");
	}
}

public class UserConfiguration : IEntityTypeConfiguration<User>
{
	public void Configure(EntityTypeBuilder<User> builder)
	{
		builder.ToTable("users");

		// prim key
		builder.HasKey(e => e.ID);
		builder.HasIndex(e => new { e.UsernameNormalized, e.NameTag }).IsUnique().HasDatabaseName("ux_users_username_normalized_name_tag");
		// closes the race between two look-alike names on one tag, which the code checks cannot
		builder.HasIndex(e => new { e.NameKey, e.NameTag }).IsUnique().HasDatabaseName("ux_users_name_key_name_tag");
		// the address is the password account's login identifier, so it is unique per account (like a provider id); the
		// mailbox it belongs to may be shared, and only a ban holds a mailbox (IdentifierHashes)
		builder.HasIndex(e => e.EmailNormalized).IsUnique().HasDatabaseName("ux_users_email_normalized");
		builder.HasIndex(e => new { e.LastSignInAt, e.ID }).IsDescending(true, true).HasDatabaseName("ix_users_last_sign_in_at");
		builder.HasIndex(e => new { e.CreatedAt, e.ID }).HasDatabaseName("ix_users_created_at");

		builder.Property(e => e.ID).HasColumnName("id").ValueGeneratedOnAdd();
		builder.Property(e => e.Username).HasColumnName("username").HasMaxLength(User.UsernameMaxLength);
		builder.Property(e => e.UsernameNormalized).HasColumnName("username_normalized").HasMaxLength(User.UsernameMaxLength);
		builder.Property(e => e.NameTag).HasColumnName("name_tag");
		builder.Property(e => e.NameKey).HasColumnName("name_key").HasMaxLength(NameKey.MaxLength);
		builder.Property(e => e.Email).HasColumnName("email").HasMaxLength(User.EmailMaxLength);
		builder.Property(e => e.EmailNormalized).HasColumnName("email_normalized").HasMaxLength(User.EmailMaxLength);
		builder.Property(e => e.EmailConfirmedAt).HasColumnName("email_confirmed_at");
		builder.Property(e => e.PasswordHash).HasColumnName("password_hash").HasMaxLength(255);
		builder.Property(e => e.SecurityStamp).HasColumnName("security_stamp").HasMaxLength(64);
		builder.Property(e => e.AuthenticatorKey).HasColumnName("authenticator_key").HasMaxLength(512);
		builder.Property(e => e.State).HasColumnName("state").HasMaxLength(16);
		builder.Property(e => e.TwoFactorEnabled).HasColumnName("two_factor_enabled");
		builder.Property(e => e.LockoutEndAt).HasColumnName("lockout_end_at");
		builder.Property(e => e.FailedSignInCount).HasColumnName("failed_sign_in_count");
		builder.Property(e => e.CreatedAt).HasColumnName("created_at");
		builder.Property(e => e.UpdatedAt).HasColumnName("updated_at");
		builder.Property(e => e.LastSignInAt).HasColumnName("last_sign_in_at");
		builder.Property(e => e.RenamedAt).HasColumnName("renamed_at");
		builder.Property(e => e.NameRequiredAt).HasColumnName("name_required_at");
	}
}

public class UserUsernameHistoryConfiguration : IEntityTypeConfiguration<UserUsernameHistory>
{
	public void Configure(EntityTypeBuilder<UserUsernameHistory> builder)
	{
		builder.ToTable("user_username_history");

		builder.HasKey(e => e.ID);
		builder.HasIndex(e => e.UserID).HasDatabaseName("ix_user_username_history_user_id");

		builder.Property(e => e.ID).HasColumnName("id").ValueGeneratedOnAdd();
		builder.Property(e => e.UserID).HasColumnName("user_id");
		builder.Property(e => e.Username).HasColumnName("username").HasMaxLength(User.UsernameMaxLength);
		builder.Property(e => e.NameTag).HasColumnName("name_tag");
		builder.Property(e => e.ChangedAt).HasColumnName("changed_at");
		builder.Property(e => e.ChangedBy).HasColumnName("changed_by").HasMaxLength(64);
	}
}

// A two-factor recovery code of a password account: only its SHA-256, and when it was used
public class UserRecoveryCode
{
	public Int64 ID { get; set; }
	public Int64 UserID { get; set; }
	public string CodeHash { get; set; } = String.Empty;
	public DateTime CreatedAt { get; set; }
	public DateTime? UsedAt { get; set; }
}

public class UserRecoveryCodeConfiguration : IEntityTypeConfiguration<UserRecoveryCode>
{
	public void Configure(EntityTypeBuilder<UserRecoveryCode> builder)
	{
		builder.ToTable("user_recovery_codes");

		builder.HasKey(e => e.ID);
		builder.HasIndex(e => e.UserID).HasDatabaseName("ix_user_recovery_codes_user_id");

		builder.Property(e => e.ID).HasColumnName("id").ValueGeneratedOnAdd();
		builder.Property(e => e.UserID).HasColumnName("user_id");
		builder.Property(e => e.CodeHash).HasColumnName("code_hash").HasMaxLength(64);
		builder.Property(e => e.CreatedAt).HasColumnName("created_at");
		builder.Property(e => e.UsedAt).HasColumnName("used_at");
	}
}

// A version of a document the player agreed to: rules or terms. Add-only; the key keeps each version once.
public class UserAgreement
{
	public const int DocumentMaxLength = 16;

	public Int64 UserID { get; set; }
	public string Document { get; set; } = String.Empty;
	public string Version { get; set; } = String.Empty;
	public DateTime AgreedAt { get; set; }
}

public class UserAgreementConfiguration : IEntityTypeConfiguration<UserAgreement>
{
	public void Configure(EntityTypeBuilder<UserAgreement> builder)
	{
		builder.ToTable("user_agreements");

		builder.HasKey(e => new { e.UserID, e.Document, e.Version });
		builder.HasOne<User>().WithMany().HasForeignKey(e => e.UserID).OnDelete(DeleteBehavior.Cascade);

		builder.Property(e => e.UserID).HasColumnName("user_id");
		builder.Property(e => e.Document).HasColumnName("document").HasMaxLength(UserAgreement.DocumentMaxLength);
		builder.Property(e => e.Version).HasColumnName("version").HasMaxLength(GenOnlineService.Identity.AgreementDocument.VersionMaxLength);
		builder.Property(e => e.AgreedAt).HasColumnName("agreed_at");
	}
}

public class UserIdentityConfiguration : IEntityTypeConfiguration<UserIdentity>
{
	public void Configure(EntityTypeBuilder<UserIdentity> builder)
	{
		builder.ToTable("identities");

		builder.HasKey(e => e.ID);
		builder.HasIndex(e => new { e.Provider, e.ExternUid }).IsUnique().HasDatabaseName("ux_identities_provider_extern_uid");
		// one identity per provider per user, so two upstream accounts can never both land on one user
		builder.HasIndex(e => new { e.UserID, e.Provider }).IsUnique().HasDatabaseName("ux_identities_user_id_provider");

		builder.Property(e => e.ID).HasColumnName("id").ValueGeneratedOnAdd();
		builder.Property(e => e.UserID).HasColumnName("user_id");
		builder.Property(e => e.Provider).HasColumnName("provider").HasMaxLength(32);
		builder.Property(e => e.ExternUid).HasColumnName("extern_uid").HasMaxLength(128);
		builder.Property(e => e.CreatedAt).HasColumnName("created_at");
		builder.Property(e => e.LastUsedAt).HasColumnName("last_used_at");
	}
}

namespace Database
{
	public static class UserDevices
	{
		public static readonly Func<AppDbContext, long, string, string, string, Task<UserDevice?>> FindDevice =
				EF.CompileAsyncQuery(
					(AppDbContext db, long userId, string h0, string h1, string h2) =>
						db.UserDevices.FirstOrDefault(d =>
							d.UserID == userId &&
							d.HWID_0 == h0 &&
							d.HWID_1 == h1 &&
							d.HWID_2 == h2)
				);

		public static async Task RegisterUserDevice(
			AppDbContext db,
			long userId,
			string hwid_0,
			string hwid_1,
			string hwid_2,
			string ipAddr)
		{
			try
			{
				// raw versions
				string hwid_3 = hwid_0.ToUpper();
				string hwid_4 = hwid_1.ToUpper();
				string hwid_5 = hwid_2.ToUpper();

				// hashed versions
				string h0 = Helpers.ComputeMD5Hash(hwid_0).ToUpper();
				string h1 = Helpers.ComputeMD5Hash(hwid_1).ToUpper();
				string h2 = Helpers.ComputeMD5Hash(hwid_2).ToUpper();

			// basic checks and registration
			if (!hwid_3.EndsWith("YY"))
			{
				await Database.AntiCheat.FlagAccountForReview_SuspectProbes(db, userId, 0, "Logged in with potentially spoofed HWID 0");
			}

			if (!hwid_4.EndsWith("ZZ"))
			{
				await Database.AntiCheat.FlagAccountForReview_SuspectProbes(db, userId, 0, "Logged in with potentially spoofed HWID 1");
			}

			if (!hwid_5.EndsWith("ZZ"))
			{
				await Database.AntiCheat.FlagAccountForReview_SuspectProbes(db, userId, 0, "Logged in with potentially spoofed HWID 2");
			}

				// check if exists (precompiled query)
				var existing = await FindDevice(db, userId, h0, h1, h2);
				if (existing != null)
					return;

				// insert new (if doesnt exist)
				var device = new UserDevice
				{
					UserID = userId,
					HWID_0 = h0,
					HWID_1 = h1,
					HWID_2 = h2,
					HWID_3 = hwid_3,
					HWID_4 = hwid_4,
					HWID_5 = hwid_5,
					IPAddress = ipAddr
				};

				db.UserDevices.Add(device);
				await db.SaveChangesAsync();
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] RegisterUserDevice failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
			}
		}
	}
	public readonly record struct StaffPlayerRow(long ID, string Name, int NameTag, string State, DateTime CreatedAt, DateTime? LastSignInAt);

	public static class Users
	{

		private static readonly Func<AppDbContext, long, Task<bool>> _isUserAdminQuery =
			EF.CompileAsyncQuery((AppDbContext db, long userId) =>
				db.Users
				  .AsNoTracking()
				  .Where(u => u.ID == userId)
				  .Select(u => u.IsAdmin)
				  .FirstOrDefault());

		private static readonly Func<AppDbContext, long, Task<UserBanStatus?>> _getUserBanStatusQuery =
			EF.CompileAsyncQuery((AppDbContext db, long userId) =>
				db.Users
				  .AsNoTracking()
				  .Where(u => u.ID == userId)
				  .Select(u => new UserBanStatus
				  {
					  IsBanned = u.IsBanned,
					  BanReason = u.BanReason ?? String.Empty
				  })
				  .FirstOrDefault());

		private static readonly Func<AppDbContext, List<long>, IAsyncEnumerable<User>> _getUsersByIds =
		EF.CompileAsyncQuery(
			(AppDbContext db, List<long> ids) =>
				db.Users
				  .Where(u => ids.Contains(u.ID))
				  .Select(u => new User
				  {
					  ID = u.ID,
					  DisplayName = u.DisplayName
				  })
		);
		private static readonly ILogger s_log = AppLog.For(typeof(Users));

		private const int FavoriteMapMaxLength = 128;

		// Another account already uses this exact address (the login identifier). The mailbox may be shared; erased accounts
		// keep no address, and provider accounts have none, so neither holds one.
		public static Task<bool> AddressHeldByOther(AppDbContext db, string? normalizedEmail, Int64 userID, CancellationToken cancellationToken = default)
		{
			if (normalizedEmail == null)
			{
				return Task.FromResult(false);
			}
			return db.Users.AsNoTracking().AnyAsync(u => u.EmailNormalized == normalizedEmail && u.ID != userID, cancellationToken);
		}

		public static async Task<Dictionary<long, EloData>> GetBulkELOData(AppDbContext db, List<long> userIds, string game)
		{
			Dictionary<long, EloData> results = new();

			if (userIds == null || userIds.Count == 0)
				return results;

			try
			{
				results = await PlayerRatings.GetBulk(db, userIds, game);
			}
			catch (Exception ex)
			{
				s_log.LogError(ex, "GetBulkELOData failed");
			}

			foreach (long id in userIds)
			{
				if (!results.ContainsKey(id))
					results[id] = new EloData(EloConfig.BaseRating, EloConfig.BaseRating, 0);
			}

			return results;
		}

		public static async Task<User> Create(AppDbContext db, string username, Int64? userId = null)
		{
			DateTime now = DateTime.UtcNow;
			var user = new User
			{
				Username = username,
				CreatedAt = now,
				UpdatedAt = now
			};
			if (userId != null)
			{
				user.ID = userId.Value;
			}

			for (int attempt = 1; ; attempt++)
			{
				await DisplayNames.AssignNewUser(db, user, attempt);
				db.Users.Add(user);
				try
				{
					await db.SaveChangesAsync();
					return user;
				}
				catch (DbUpdateException ex) when (DbHelpers.IsUniqueViolation(ex) && attempt < DisplayNames.NewUserAttempts)
				{
					// a look-alike sign-up took the same tag at the same moment, so pick another
					db.Entry(user).State = EntityState.Detached;
				}
			}
		}


#if DEBUG
		public static readonly Func<AppDbContext, long, Task<bool>> UserExists =
        EF.CompileAsyncQuery(
            (AppDbContext db, long userId) =>
                db.Users.Any(u => u.ID == userId)
        );

		internal static async Task CreateUserIfNotExists_DevAccount(
		AppDbContext db, long userId, string displayName)
		{
			// Normalize input
			displayName = displayName?.Trim();

			// Fast existence check
			bool exists = await UserExists(db, userId);

			if (!exists)
			{
				// needs try catch because debug client spams this
				try
				{
					db.Users.Add(new User
					{
						ID = userId,
						AccountType = EAccountType.DevAccount,
						DisplayName = displayName
					});

					await db.SaveChangesAsync();
				}
				catch
				{

				}
			}
		}

#endif

		public static async Task<bool> IsUserAdmin(AppDbContext db, long userId)
		{
			try
			{
				return await _isUserAdminQuery(db, userId);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] IsUserAdmin failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
				return false;
			}
		}

		public static async Task<Dictionary<long, string>> GetDisplayNameBulk(AppDbContext db, List<long> lstUserIDs)
		{
			var dict = new Dictionary<long, string>(lstUserIDs.Count);

			try
			{
				await foreach (var user in _getUsersByIds(db, lstUserIDs))
				{
					if (user.DisplayName is not null)
					{
						dict[user.ID] = user.DisplayName;
					}
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] GetDisplayNameBulk failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
			}

			return dict;
		}

		public static async Task<UserBanStatus?> GetUserBanStatus(AppDbContext db, long userId)
		{
			try
			{
				return await _getUserBanStatusQuery(db, userId);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] GetUserBanStatus failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
				return null;
			}
		}

		public static async Task<bool> Exists(AppDbContext db, long userId)
		{
			return await db.Users.AsNoTracking().AnyAsync(u => u.ID == userId);
		}

		public static async Task<string> GetDisplayName(AppDbContext db, long userId)
		{
			try
			{
				return await db.Users.AsNoTracking().Where(u => u.ID == userId).Select(u => u.Username).FirstOrDefaultAsync() ?? string.Empty;
			}
			catch (Exception ex)
			{
				s_log.LogError(ex, "GetDisplayName failed");
				return string.Empty;
			}
		}

		public static async Task<UserLobbyPreferences?> GetUserLobbyPreferences(AppDbContext db, long userId)
		{
			try
			{
				PlayerPreference? row = await db.PlayerPreferences.AsNoTracking().FirstOrDefaultAsync(p => p.UserID == userId);
				if (row == null)
				{
					return new UserLobbyPreferences();
				}

				return new UserLobbyPreferences
				{
					favorite_color = row.Color ?? -1,
					favorite_side = row.Side ?? -1,
					favorite_map = row.Map ?? String.Empty,
					favorite_starting_money = row.StartingMoney ?? -1,
					favorite_limit_superweapons = row.LimitSuperweapons ?? false
				};
			}
			catch (Exception ex)
			{
				s_log.LogError(ex, "GetUserLobbyPreferences failed");
				return null;
			}
		}

		private static async Task SetPreference(AppDbContext db, long userId, Action<PlayerPreference> apply, string operation)
		{
			for (int attempt = 0; attempt < 2; attempt++)
			{
				try
				{
					PlayerPreference? row = await db.PlayerPreferences.AsTracking().FirstOrDefaultAsync(p => p.UserID == userId);
					if (row == null)
					{
						row = new PlayerPreference { UserID = userId };
						db.PlayerPreferences.Add(row);
					}

					apply(row);
					row.UpdatedAt = DateTime.UtcNow;
					await db.SaveChangesAsync();
					return;
				}
				catch (DbUpdateException ex) when (attempt == 0 && DbHelpers.IsUniqueViolation(ex))
				{
					// A concurrent call created the row first, so the second attempt updates it
					db.ChangeTracker.Clear();
				}
				catch (Exception ex)
				{
					s_log.LogError(ex, "{Operation} failed", operation);
					db.ChangeTracker.Clear();
					return;
				}
			}
		}

		public static Task SetFavorite_LimitSuperweapons(AppDbContext db, long userId, bool bLimitSuperweapons)
		{
			return SetPreference(db, userId, p => p.LimitSuperweapons = bLimitSuperweapons, "SetFavorite_LimitSuperweapons");
		}

		public static Task SetFavorite_Map(AppDbContext db, long userId, string strMap)
		{
			string cleanMap = TextSanitizer.Clean(strMap, FavoriteMapMaxLength);
			return SetPreference(db, userId, p => p.Map = cleanMap, "SetFavorite_Map");
		}

		public static async Task UpdateLastLoginData(AppDbContext db, long userId, string ipAddr)
		{
			try
			{
				await db.Users
					.Where(u => u.ID == userId)
					.ExecuteUpdateAsync(setters => setters
						.SetProperty(u => u.LastLogin, DateTime.UtcNow)
						.SetProperty(u => u.LastIPAddress, ipAddr)
					);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] UpdateLastLoginData failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
			}
		}

		public static Task SetFavorite_StartingMoney(AppDbContext db, long userId, int startingMoney)
		{
			return SetPreference(db, userId, p => p.StartingMoney = startingMoney, "SetFavorite_StartingMoney");
		}

		public static async Task SetFavorite_Side(
			AppDbContext db,
			long userId,
			int side)
		{
			try
			{
				await db.Users.Where(u => u.ID == userId).ExecuteUpdateAsync(setters => setters.SetProperty(u => u.FavoriteSide, side));
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] SetFavorite_Side failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
			}
		}

		public static async Task<bool> SetDisplayName(AppDbContext db, long userId, string newName)
		{
			try
			{
				bool nameTaken = await db.Users
					.AnyAsync(u => u.ID != userId && u.DisplayName.ToLower() == newName.ToLower());

				if (nameTaken)
					return false;

				await db.Users
					.Where(u => u.ID == userId)
					.ExecuteUpdateAsync(setters => setters
						.SetProperty(u => u.DisplayName, newName)
					);

				return true;
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] SetDisplayName failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
				return false;
			}
		}

		public static async Task SetFavorite_Color(
			AppDbContext db,
			long userId,
			int color)
		{
			try
			{
				await db.Users.Where(u => u.ID == userId).ExecuteUpdateAsync(setters => setters.SetProperty(u => u.FavoriteColor, color));
			}
			catch (Exception ex)
			{
				Console.WriteLine($"[ERROR] SetFavorite_Color failed: {ex.Message}");
				SentrySdk.CaptureException(ex);
			}
		}

		// The external leaderboard rates Zero Hour only, so this is the Zero Hour rating
		public static async Task<EloData> GetELOData(AppDbContext db, long userId)
		{
			try
			{
				var apiElo = await ExternalLeaderboardsClient.GetEloFromApi(userId);
				if (apiElo != null)
				{
					// The stored rating is the fallback when the external API is unavailable
					await SaveELOData(db, userId, ClientGames.ZeroHour, apiElo);
					return apiElo;
				}
			}
			catch (Exception ex)
			{
				s_log.LogError(ex, "GetELOData API call failed");
			}

			try
			{
				Dictionary<long, EloData> stored = await PlayerRatings.GetBulk(db, new List<long> { userId }, ClientGames.ZeroHour);
				if (stored.TryGetValue(userId, out EloData? result))
					return result;
			}
			catch (Exception ex)
			{
				s_log.LogError(ex, "GetELOData fallback failed");
			}

			return new EloData(EloConfig.BaseRating, EloConfig.BaseRating, 0);
		}

		public static async Task SaveELOData(AppDbContext db, long userId, string game, EloData newEloData, CancellationToken cancellationToken = default)
		{
			try
			{
				await PlayerRatings.Save(db, userId, game, newEloData, cancellationToken);
			}
			catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
			{
				throw;
			}
			catch (Exception ex)
			{
				s_log.LogError(ex, "SaveELOData failed");
			}
		}

		public static async Task<bool> SaveExternalELOData(AppDbContext db, long userId, EloData newEloData, CancellationToken cancellationToken = default)
		{
			ArgumentNullException.ThrowIfNull(db);
			ArgumentNullException.ThrowIfNull(newEloData);

			if (!await db.Users.AnyAsync(u => u.ID == userId, cancellationToken))
			{
				return false;
			}

			await PlayerRatings.Save(db, userId, ClientGames.ZeroHour, newEloData, cancellationToken);
			return true;
		}
	}
}
