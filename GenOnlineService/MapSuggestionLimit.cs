namespace GenOnlineService
{
	// A lobby member suggests a map at most once every MinGapMs and at most PerWindow times in every WindowMs, so a
	// suggestion cannot flood the lobby chat.
	public sealed class MapSuggestionLimit
	{
		public const int MinGapMs = 10000;
		public const int PerWindow = 3;
		public const int WindowMs = 60000;

		private readonly Queue<DateTimeOffset> m_recent = new();

		public bool TryTake(DateTimeOffset now, out long retryAfterMs)
		{
			while (m_recent.Count > 0 && now - m_recent.Peek() >= TimeSpan.FromMilliseconds(WindowMs))
			{
				m_recent.Dequeue();
			}

			retryAfterMs = 0;
			if (m_recent.Count > 0)
			{
				DateTimeOffset last = m_recent.Last();
				retryAfterMs = Math.Max(retryAfterMs, (long)(last.AddMilliseconds(MinGapMs) - now).TotalMilliseconds);
			}
			if (m_recent.Count >= PerWindow)
			{
				retryAfterMs = Math.Max(retryAfterMs, (long)(m_recent.Peek().AddMilliseconds(WindowMs) - now).TotalMilliseconds);
			}
			if (retryAfterMs > 0)
			{
				return false;
			}

			m_recent.Enqueue(now);
			return true;
		}
	}
}
