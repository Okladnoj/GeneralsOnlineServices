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

using GenOnlineService.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace GenOnlineService
{
	public static class UsersCli
	{
		private const string Usage =
			"Usage:\n"
			+ "  GenOnlineService users password-reset <user_id> [--password-stdin] [--reason <text>]\n"
			+ "  GenOnlineService users two-factor-reset <user_id> [--reason <text>]\n"
			+ "  GenOnlineService users name-reset <user_id> [--reason <text>]\n"
			+ "  GenOnlineService users delete <user_id> --reason <text> --yes\n"
			+ "  GenOnlineService users discord-bot-link <user_id> --discord <discord_user_id> | --clear\n"
			+ "password-reset prints a new random password once, or sets the one read from standard input with --password-stdin.\n"
			+ "Both end the account's lockout, revoke every sign-in of the game with its refresh tokens, and sign it out of the website within a minute.\n"
			+ "name-reset replaces an inappropriate player name with a placeholder and ends every sign-in; the player chooses a new name when signing in again.\n"
			+ "delete erases the account on its owner's request and cannot be undone: the personal data goes, the account id stays with a\n"
			+ "neutral name so matches, ratings and bans keep it, and the name leaves the player's matches. While a ban is active its device\n"
			+ "ids and sign-in provider ids stay (as hashes) until the ban ends. --yes confirms; the reason (the request) is required.\n"
			+ "discord-bot-link sets (or with --clear removes) the Discord account the bot treats as this user for its staff commands; it is never a sign-in.";

		private sealed class CliException : Exception
		{
			public CliException(string message) : base(message) { }
		}

		private sealed class ConfiguredDbContextFactory : IDbContextFactory<AppDbContext>
		{
			public AppDbContext CreateDbContext() => Program.OpenConfiguredDbContext();
		}

		private sealed record Arguments(string Command, Int64 UserID, bool PasswordFromStdin, string? Reason, bool Confirmed, string? Discord = null, bool Clear = false);

		private static Arguments Parse(string[] args)
		{
			if (args.Length < 3 || !Int64.TryParse(args[2], NumberStyles.None, CultureInfo.InvariantCulture, out Int64 userID))
			{
				throw new CliException(Usage);
			}

			string command = args[1].ToLowerInvariant();
			if (command != "password-reset" && command != "two-factor-reset" && command != "name-reset" && command != "delete" && command != "discord-bot-link")
			{
				throw new CliException(Usage);
			}

			bool fromStdin = false;
			bool confirmed = false;
			bool clear = false;
			string? reason = null;
			string? discord = null;
			for (int i = 3; i < args.Length; i++)
			{
				if (args[i].Equals("--password-stdin", StringComparison.OrdinalIgnoreCase) && command == "password-reset")
				{
					fromStdin = true;
				}
				else if (args[i].Equals("--yes", StringComparison.OrdinalIgnoreCase) && command == "delete")
				{
					confirmed = true;
				}
				else if (args[i].Equals("--discord", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length && command == "discord-bot-link")
				{
					discord = args[++i];
				}
				else if (args[i].Equals("--clear", StringComparison.OrdinalIgnoreCase) && command == "discord-bot-link")
				{
					clear = true;
				}
				else if (args[i].Equals("--reason", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length && command != "discord-bot-link")
				{
					reason = args[++i];
				}
				else
				{
					// no --password: a password on the command line ends up in shell history and process lists
					throw new CliException($"Unknown option or missing value: {args[i]}{Environment.NewLine}{Usage}");
				}
			}

			if (command == "delete" && (String.IsNullOrWhiteSpace(reason) || !confirmed))
			{
				throw new CliException($"delete cannot be undone: give the request as --reason <text> and confirm with --yes.{Environment.NewLine}{Usage}");
			}

			if (command == "discord-bot-link" && (discord == null) == !clear)
			{
				throw new CliException($"discord-bot-link takes either --discord <discord_user_id> or --clear.{Environment.NewLine}{Usage}");
			}

			return new Arguments(command, userID, fromStdin, reason, confirmed, discord, clear);
		}

		private static string CliActor()
		{
			string actor = "cli:" + Environment.UserName;
			return actor.Length > 64 ? actor.Substring(0, 64) : actor;
		}

		// The CLI has no rank: it is how an owner, whom nobody outranks, links their own Discord account
		private static async Task<int> LinkDiscordBot(AppDbContext db, Arguments parsed)
		{
			if (!await Database.Users.Exists(db, parsed.UserID))
			{
				throw new CliException($"No user with id {parsed.UserID}.");
			}

			var actor = new Database.ModerationActor { Kind = AuditActorKinds.Cli, Name = CliActor(), Source = ModerationSources.Cli };
			if (parsed.Clear)
			{
				Console.WriteLine(await Database.DiscordBotLinks.Clear(db, parsed.UserID, actor)
					? $"User {parsed.UserID} has no Discord account linked for the bot any more."
					: $"User {parsed.UserID} had no Discord account linked for the bot.");
				return 0;
			}

			if (!Database.DiscordBotLinks.TryParse(parsed.Discord, out Int64 discordUserID))
			{
				throw new CliException("A Discord user id is 15 to 20 digits.");
			}
			Console.WriteLine($"The bot treats Discord user {discordUserID} as user {parsed.UserID}.");
			return 0;
		}
	}
}
