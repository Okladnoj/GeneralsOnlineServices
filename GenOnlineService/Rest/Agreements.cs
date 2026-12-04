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

using GenOnlineService.Api;
using GenOnlineService.Identity;
using GenOnlineService.OpenApi;
using GenOnlineService.Realtime;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GenOnlineService.Rest
{
	public sealed record AgreementDocumentState
	{
		public string Document { get; init; } = "";
		public string Version { get; init; } = "";
		// yyyy-MM-dd, null when the operator gave no date
		public string? Date { get; init; }
		public string Url { get; init; } = "";
		public AgreedVersion? Agreed { get; init; }
		public bool Owed { get; init; }
	}

	// May be older than the current version
	public sealed record AgreedVersion
	{
		public string Version { get; init; } = "";
		public DateTime AgreedAt { get; init; }
	}

	public sealed record AgreementsResponse
	{
		public IReadOnlyList<AgreementDocumentState> Documents { get; init; } = [];
		public string? PrivacyUrl { get; init; }
		// in the order the sign-in asks
		public IReadOnlyList<string> Owed { get; init; } = [];
	}

	public sealed record AcceptAgreementRequest
	{
		public string? Document { get; init; }
		public string? Version { get; init; }
	}
}
