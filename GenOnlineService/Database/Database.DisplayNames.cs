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

using System.Globalization;

public sealed record NameChange(Int64 UserID, string OldName, int OldTag, string NewName, int NewTag)
{
	public bool NameChanged => !String.Equals(OldName, NewName, StringComparison.Ordinal);
}

public enum LocalRenameOutcome
{
	Unchanged,
	NotFound,
	Taken
}

public sealed class NameTagsExhaustedException : Exception
{
}

namespace Database
{
	// name is not unique, name#tag is. Tags follow the name (NameTags) and every pair a player held stays reserved (name_reservations).
	// Look-alikes count as one name: NameKey is
	// unique with the tag (ux_users_name_key_name_tag, ux_name_reservations_name_key_name_tag).
	public static class DisplayNames
	{
		public const int MinTag = 1;
		public const int MaxTag = 9999;

		public const int NewUserAttempts = 8;

		public static string FormatTag(int tag) => tag.ToString("D4", CultureInfo.InvariantCulture);

		public static string Format(string name, int tag) => $"{name}#{FormatTag(tag)}";

		// Sets a new, unsaved user's normalized name, key and tag (TagFor), and reserves the pair for the user. The id is only
		// known after the insert, so a sign-up uses the candidates of user id 0 unless the caller gave an id. Two look-alike
		// sign-ups that pick the same tag at once meet a unique index, and the caller retries with the next attempt, up to
		// NewUserAttempts; only the first attempt is deterministic.
		public static async Task AssignNewUser(AppDbContext db, User user, int attempt = 1)
		{

			user.UsernameNormalized = NameNormalizer.Normalize(user.Username);
		}

		// neutral name of an account that still owes a chosen one, "Player" and six digits, so pending accounts spread over many names
		public static string Placeholder() => "Player" + Random.Shared.Next(0, 1_000_000).ToString("D6", CultureInfo.InvariantCulture);

		public static bool IsPlaceholderShaped(string name)
			=> name.Length == 12 && name.StartsWith("Player", StringComparison.OrdinalIgnoreCase) && name.AsSpan(6).IndexOfAnyExceptInRange('0', '9') < 0;
	}
}
