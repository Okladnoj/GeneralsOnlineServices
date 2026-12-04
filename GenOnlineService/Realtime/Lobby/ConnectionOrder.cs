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

namespace GenOnlineService.Realtime
{
	public readonly record struct PeerPairState(int Attempt, int Step);

	public readonly record struct PeerCandidate(string Transport, bool Relay);

	// Transport and Relay are those of the first candidate
	public readonly record struct PeerStepValues(int Attempt, IReadOnlyList<PeerCandidate> Candidates, int TimeoutS)
	{
	}

	// The connection order of a pair: direct GNS raced against a plugin transport both members share, or direct GNS alone
	// when they share none, then GNS over TURN alone
	public static class ConnectionOrder
	{
		public const string Gns = "gns";

		public static bool IsTransportName(string? name)
		{
			foreach (char c in name)
			{
				if (!(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_'))
				{
					return false;
				}
			}
			return true;
		}

		// The supported provider both members listed, the first in ordinal order when they share several, null when they share none.
		// A null list means the member has not sent SetPeerTransports in its current session and counts as listing none
		public static string? SharedTransport(IReadOnlyList<string>? a, IReadOnlyList<string>? b, IEnumerable<string> supported)
		{
			if (a == null || b == null)
			{
				return null;
			}
			return a.Where(name => b.Contains(name, StringComparer.Ordinal) && supported.Contains(name, StringComparer.Ordinal)).Order(StringComparer.Ordinal).FirstOrDefault();
		}
	}

	// The connection order of every pair of one lobby, keyed by the unordered pair and used only under the lobby gate
	public sealed class PeerPairs
	{
		private readonly Dictionary<(long Low, long High), string> m_winners = new();

		private static (long Low, long High) Key(long userA, long userB) => (Math.Min(userA, userB), Math.Max(userA, userB));

		// The transport a member reported its link to the other member on, the next race lists it first
		public void SetWinner(long userA, long userB, string transport) => m_winners[Key(userA, userB)] = transport;
	}
}
