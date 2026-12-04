/*
**    GeneralsOnline Game Services - Backend Services for Command & Conquer Generals Online: Zero Hour
**    Copyright (C) 2025  GeneralsOnline Development Team
**
**    This program is free software: you can redistribute it and/or modify
**    it under the terms of the GNU Affero General Public License as
**    published by the Free Software Foundation, either version 3 of the
**    License, or (at your option) any later version.
*/

using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;

using GenOnlineService.Realtime;

namespace GenOnlineService
{
	public enum EModerationResult
	{
		Success,
		TargetNotOnline,
		ReasonTooLong
	}

	public enum EModerationAction
	{
		Ban,
		Kick
	}

	public sealed class ModerationResult
	{
		public EModerationResult Result { get; init; }
		public string TargetDisplayName { get; init; } = String.Empty;

		public Int64 SanctionID { get; init; }
	}

	public static class ModerationManager
	{
		private static readonly ILogger s_log = AppLog.For(typeof(ModerationManager));
		public const int MaximumReasonLength = 512;
	}
}
