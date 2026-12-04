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

using System.Text.Json.Serialization;

namespace GenOnlineService.Realtime
{
	// The answer to every hub method: {ok, data} or {ok:false, code, params}
	public sealed class Result<T> where T : class
	{
		public bool Ok { get; init; }
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public T? Data { get; init; }
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public string? Code { get; init; }
		[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
		public object? Params { get; init; }
	}

	public readonly record struct Failure(string Code, object Params);

	public static class Result
	{

		public static Result<T> Success<T>(T data) where T : class => new Result<T> { Ok = true, Data = data };

		public static Failure Fail(string code, object? parameters = null) => new Failure(code, parameters ?? Empty.Instance);

		public static Failure Forbidden(string permission) => Fail(ErrorCodes.Forbidden, new { Permission = permission });

		public static Failure Invalid(string field) => Fail(ErrorCodes.InvalidArgument, new { Field = field });

		public static Failure NotFound(string what) => Fail(ErrorCodes.NotFound, new { What = what });
	}

	public static class ErrorCodes
	{
		public const string Forbidden = "forbidden";
		public const string InvalidArgument = "invalid_argument";
		public const string NotFound = "not_found";
		public const string RateLimited = "rate_limited";
		public const string ReportDuplicate = "report.duplicate";
		public const string NameLength = "name.length";
		public const string NameWhitespace = "name.whitespace";
		public const string NameReserved = "name.reserved";
		public const string NameTaken = "name.taken";
		public const string NameUnavailable = "name.unavailable";
		public const string ServerAnnouncement = "server.announcement";
		public const string SocialFriendListFull = "social.friend_list_full";
		public const string ModerationTargetOutranks = "moderation.target_outranks";
	}

	public static class CloseCodes
	{
		public const string AuthRevoked = "auth.revoked";
	}
}
