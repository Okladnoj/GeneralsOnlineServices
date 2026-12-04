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

using Microsoft.AspNetCore.Mvc;
using System.Text.Json;

namespace GenOnlineService.Api
{
	using GenOnlineService.Realtime;

	public static class ApiResults
	{

		public static int StatusOf(string code) => code switch
		{
			ErrorCodes.InvalidArgument => StatusCodes.Status400BadRequest,
			ErrorCodes.Forbidden or ErrorCodes.ModerationTargetOutranks => StatusCodes.Status403Forbidden,
			ErrorCodes.NotFound => StatusCodes.Status404NotFound,
			ErrorCodes.ReportDuplicate => StatusCodes.Status409Conflict,
			ErrorCodes.RateLimited => StatusCodes.Status429TooManyRequests,
			ErrorCodes.NameUnavailable => StatusCodes.Status503ServiceUnavailable,
			_ => StatusCodes.Status422UnprocessableEntity
		};

		public static ApiError BodyOf(Failure failure) => new ApiError { Error = failure.Code, Params = failure.Params };
	}
}
