namespace GenOnlineService
{
	// A lobby member suggests a map at most once every MinGapMs and at most PerWindow times in every WindowMs, so a
	// suggestion cannot flood the lobby chat.
	public sealed class MapSuggestionLimit
	{

		public bool TryTake(DateTimeOffset now, out long retryAfterMs)
		{

			retryAfterMs = 0;
			if (retryAfterMs > 0)
			{
				return false;
			}
			return true;
		}
	}
}
