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

using System.Text.Json;

namespace GenOnlineService.Portal.Client
{
	// The lines of the live chat log, newest first, kept to Cap lines so a long open page never grows without end
	public sealed class PortalChatFeed
	{
		public const int Cap = 500;

		private readonly List<PortalChatLogLine> m_lines = [];
		private readonly List<PortalChatLogLine> m_held = [];
		private readonly HashSet<long> m_ids = [];

		public IReadOnlyList<PortalChatLogLine> Lines => m_lines;

		// Lines that arrived while paused, shown on resume
		public int Held => m_held.Count;

		public bool Paused { get; private set; }

		// The newest line the stream has passed, so a reconnect resumes after it
		public long? LastId { get; private set; }

		public void Seed(IEnumerable<PortalChatLogLine> newestFirst)
		{
			m_lines.Clear();
			m_held.Clear();
			m_ids.Clear();
			foreach (PortalChatLogLine line in newestFirst.Take(Cap))
			{
				if (m_ids.Add(line.Id))
				{
					m_lines.Add(line);
				}
			}
		}

		public void Pass(long id) => LastId = Math.Max(LastId ?? 0, id);

		public void Add(PortalChatLogLine line)
		{
			Pass(line.Id);
			if (!m_ids.Add(line.Id))
			{
				return;
			}
			List<PortalChatLogLine> target = Paused ? m_held : m_lines;
			target.Insert(0, line);
			Trim(target);
		}

		public void Pause() => Paused = true;

		public void Resume()
		{
			Paused = false;
			m_lines.InsertRange(0, m_held);
			m_held.Clear();
			Trim(m_lines);
		}

		public void Replace(PortalChatLogLine line)
		{
			int index = m_lines.FindIndex(l => l.Id == line.Id);
			if (index >= 0)
			{
				m_lines[index] = line;
			}
		}

		private void Trim(List<PortalChatLogLine> lines)
		{
			while (lines.Count > Cap)
			{
				m_ids.Remove(lines[^1].Id);
				lines.RemoveAt(lines.Count - 1);
			}
		}

		// Reads one line of a server-sent event stream: an id moves the resume point, a data line holds one chat line
		public void Read(string line, JsonSerializerOptions options)
		{
			if (line.StartsWith("id: ", StringComparison.Ordinal) && long.TryParse(line.AsSpan(4), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out long id))
			{
				Pass(id);
			}
			else if (line.StartsWith("data: ", StringComparison.Ordinal) && JsonSerializer.Deserialize<PortalChatLogLine>(line.AsSpan(6), options) is PortalChatLogLine chat)
			{
				Add(chat);
			}
		}
	}
}
