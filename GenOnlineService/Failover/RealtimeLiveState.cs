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

using System.Collections.Concurrent;

namespace GenOnlineService.Failover
{
	public sealed class LiveStateWriter
	{
		private readonly ConcurrentDictionary<string, long> m_epochs = new(StringComparer.Ordinal);

		public bool Owns(string key) => m_epochs.ContainsKey(key);
	}

	public static class RealtimeLiveState
	{
		private static LiveStateWriter? s_writer;

		public static bool Enabled => Volatile.Read(ref s_writer) != null;

		public static bool Owns(string key) => Volatile.Read(ref s_writer)?.Owns(key) ?? true;
	}
}
