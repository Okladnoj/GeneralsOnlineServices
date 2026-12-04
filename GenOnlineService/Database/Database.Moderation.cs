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


// Local rows are managed in this environment, upstream rows are replaced at each sign-in through that provider
public static class AuthoritySources
{
	public const string Local = "local";
	public const string UpstreamPrefix = "upstream:";
}

public static class SanctionTypes
{
	public const string Mute = "mute";
	public const string Ban = "ban";
}

public static class AuditActorKinds
{
	public const string User = "user";
	public const string Cli = "cli";
	public const string ServiceAccount = "service_account";
}

public static class AuditTargetKinds
{
	public const string User = "user";
	public const string Client = "client";
}

public static class ModerationActions
{
	public const string Ban = "ban";
	public const string SanctionEvidence = "sanction_evidence";
}

public static class ModerationSources
{
	public const string Cli = "cli";
	public const string Api = "api";
}

namespace Database
{
	public sealed class ModerationActor
	{
		public string Kind { get; init; } = AuditActorKinds.Cli;
		public Int64? UserID { get; init; }
		public string Name { get; init; } = String.Empty;
		public string Source { get; init; } = String.Empty;
	}

	public static class Moderation
	{
	}
}
