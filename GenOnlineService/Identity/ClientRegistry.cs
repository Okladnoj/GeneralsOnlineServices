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


public static class ClientKinds
{
	public const string App = "app";
}

public static class ClientGames
{
	public const string ZeroHour = "zerohour";
	public const string Generals = "generals";

	public static readonly IReadOnlyList<string> Rated = new[] { ZeroHour, Generals };

	// The game a rating or leaderboard counts a build under, since every client before Generals was Zero Hour
	public static string RatedOf(string game) => game == Generals ? Generals : ZeroHour;
}
