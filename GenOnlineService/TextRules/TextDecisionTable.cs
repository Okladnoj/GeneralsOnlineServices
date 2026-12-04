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
using System.Text.Json.Serialization;

namespace GenOnlineService.TextRules
{
	// Impersonation and reserved words count only apart, never as block or flag
	public sealed class TextRuleFacts
	{
		public string Kind { get; init; } = TextKinds.Chat;
		public int Matches { get; init; }
		public int Block { get; init; }
		public int Flag { get; init; }

		// Block words at the extreme level, and block words that staff added: the only words the default chat rules refuse
		public int Extreme { get; init; }
		public int Custom { get; init; }
		public int Slur { get; init; }
		public int Sexual { get; init; }
		public int Profanity { get; init; }
		public int Insult { get; init; }
		public int Impersonation { get; init; }
		public int Reserved { get; init; }

		public static TextRuleFacts Of(string kind, IReadOnlyCollection<TextHit> hits)
		{
			List<TextTermInfo> terms = hits.Select(h => h.Term).DistinctBy(t => (t.ID, t.Term, t.Language)).ToList();
			List<TextTermInfo> rated = terms.Where(t => !TextCategories.IsNameOnly(t.Category)).ToList();
			return new TextRuleFacts
			{
				Kind = kind,
				Matches = terms.Count,
				Block = rated.Count(t => t.Severity == TextSeverities.Block),
				Flag = rated.Count(t => t.Severity == TextSeverities.Flag),
				Extreme = rated.Count(t => t.Level == TextLevels.Extreme),
				Custom = rated.Count(t => t.Severity == TextSeverities.Block && t.Source == TextRuleSources.Staff),
				Slur = terms.Count(t => t.Category == TextCategories.Slur),
				Sexual = terms.Count(t => t.Category == TextCategories.Sexual),
				Profanity = terms.Count(t => t.Category == TextCategories.Profanity),
				Insult = terms.Count(t => t.Category == TextCategories.Insult),
				Impersonation = terms.Count(t => t.Category == TextCategories.Impersonation),
				Reserved = terms.Count(t => t.Category == TextCategories.Reserved)
			};
		}
	}

	// The rule is the word class that decided, null when the text is allowed
	public sealed record TextRuleDecision(string Outcome, string? Rule, string? Message = null);

	// The word classes a matched word counts in. A word counts in every class it belongs to: its category, block or flag words by its
	// severity, extreme by its level and staff words when staff added a block word. Name only words count in their category only.
	public static class TextWordClasses
	{
		public const string BlockWords = "block_words";
		public const string FlagWords = "flag_words";
		public const string Extreme = "extreme";
		public const string Custom = "custom";

		public static readonly IReadOnlyList<string> All =
		[
			BlockWords, FlagWords, Extreme, Custom,
			TextCategories.Slur, TextCategories.Sexual, TextCategories.Profanity, TextCategories.Insult, TextCategories.Impersonation, TextCategories.Reserved
		];

		public static int CountOf(TextRuleFacts facts, string wordClass) => wordClass switch
		{
			BlockWords => facts.Block,
			FlagWords => facts.Flag,
			Extreme => facts.Extreme,
			Custom => facts.Custom,
			TextCategories.Slur => facts.Slur,
			TextCategories.Sexual => facts.Sexual,
			TextCategories.Profanity => facts.Profanity,
			TextCategories.Insult => facts.Insult,
			TextCategories.Impersonation => facts.Impersonation,
			TextCategories.Reserved => facts.Reserved,
			_ => 0
		};
	}

	public sealed record TextKindDecisions
	{
		// Word class to outcome, a class left out allows
		public IReadOnlyDictionary<string, string> Cells { get; init; } = new Dictionary<string, string>();

		// Plain text the player reads when the text is blocked, null for none
		public string? Message { get; init; }
	}

	// What each text kind does with each word class: the strongest outcome of the classes the matched words count in decides
	public sealed record TextDecisionTable
	{
		public const string SettingKey = "text_rules.decisions";
		public const int MaximumMessageLength = 200;

		public static readonly JsonSerializerOptions Json = new()
		{
			PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
			UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
			WriteIndented = false
		};

		public IReadOnlyDictionary<string, TextKindDecisions> Kinds { get; init; } = new Dictionary<string, TextKindDecisions>();

		// The rules every service release before the table shipped with
		public static readonly TextDecisionTable Defaults = new()
		{
			Kinds = new Dictionary<string, TextKindDecisions>(StringComparer.Ordinal)
			{
				[TextKinds.DisplayName] = new TextKindDecisions
				{
					Cells = Cells((TextWordClasses.BlockWords, TextOutcomes.Block), (TextWordClasses.FlagWords, TextOutcomes.Block), (TextCategories.Impersonation, TextOutcomes.Block), (TextCategories.Reserved, TextOutcomes.Block))
				},
				[TextKinds.LobbyName] = new TextKindDecisions
				{
					Cells = Cells((TextWordClasses.BlockWords, TextOutcomes.Block))
				},
				// the other words only feed the filter list: players choose how much of it their client applies
				[TextKinds.Chat] = new TextKindDecisions
				{
					Cells = Cells((TextWordClasses.Extreme, TextOutcomes.Block), (TextWordClasses.Custom, TextOutcomes.Block), (TextWordClasses.FlagWords, TextOutcomes.Flag))
				}
			}
		};

		// Every class of every kind, so the stored table and the portal always show the whole grid
		public static IReadOnlyDictionary<string, string> Cells(params (string Class, string Outcome)[] set) =>
			TextWordClasses.All.ToDictionary(c => c, c => set.FirstOrDefault(s => s.Class == c).Outcome ?? TextOutcomes.Allow, StringComparer.Ordinal);

		public string CellOf(string kind, string wordClass) =>
			Kinds.TryGetValue(kind, out TextKindDecisions? decisions) && decisions.Cells.TryGetValue(wordClass, out string? outcome) ? outcome : TextOutcomes.Allow;

		// The filter list is served while a chat cell flags, as flagged chat words are the list players filter
		public bool Filtering => TextWordClasses.All.Any(c => CellOf(TextKinds.Chat, c) == TextOutcomes.Flag);

		public TextRuleDecision Decide(TextRuleFacts facts)
		{
			string outcome = TextOutcomes.Allow;
			string? decidedBy = null;
			foreach (string wordClass in TextWordClasses.All)
			{
				string cell = CellOf(facts.Kind, wordClass);
				if (TextWordClasses.CountOf(facts, wordClass) > 0 && TextOutcomes.Strength(cell) > TextOutcomes.Strength(outcome))
				{
					(outcome, decidedBy) = (cell, wordClass);
				}
			}
			string? message = outcome == TextOutcomes.Block && Kinds.TryGetValue(facts.Kind, out TextKindDecisions? decisions) ? decisions.Message : null;
			return new TextRuleDecision(outcome, decidedBy, message);
		}

		public static string Serialize(TextDecisionTable table) => JsonSerializer.Serialize(table, Json);

		// A table with a problem is never stored; the reason names the kind and the class
		public static (TextDecisionTable? Table, string? Error) Parse(string? json)
		{
			TextDecisionTable? table;
			try
			{
				table = String.IsNullOrWhiteSpace(json) ? null : JsonSerializer.Deserialize<TextDecisionTable>(json, Json);
			}
			catch (JsonException ex)
			{
				return (null, "not a decision table: " + ex.Message);
			}
			if (table?.Kinds == null)
			{
				return (null, "the table is empty");
			}
			foreach ((string kind, TextKindDecisions decisions) in table.Kinds)
			{
				if (!TextKinds.IsKnown(kind))
				{
					return (null, $"{kind} is not a text kind");
				}
				if (decisions?.Cells == null)
				{
					return (null, $"{kind}: the cells are missing");
				}
				foreach ((string wordClass, string outcome) in decisions.Cells)
				{
					if (!TextWordClasses.All.Contains(wordClass, StringComparer.Ordinal))
					{
						return (null, $"{kind}: {wordClass} is not a word class");
					}
					if (!TextOutcomes.All.Contains(outcome, StringComparer.Ordinal))
					{
						return (null, $"{kind} {wordClass}: the outcome is one of {String.Join(", ", TextOutcomes.All)}");
					}
				}
				if (decisions.Message != null && (decisions.Message.Length is 0 or > MaximumMessageLength || decisions.Message.Any(Char.IsControl)))
				{
					return (null, $"{kind}: the message is plain text of 1 to {MaximumMessageLength} characters");
				}
			}
			// a kind left out keeps its default, so a table always decides every kind
			var kinds = new Dictionary<string, TextKindDecisions>(Defaults.Kinds, StringComparer.Ordinal);
			foreach ((string kind, TextKindDecisions decisions) in table.Kinds)
			{
				kinds[kind] = decisions with { Cells = TextWordClasses.All.ToDictionary(c => c, c => decisions.Cells.TryGetValue(c, out string? o) ? o : TextOutcomes.Allow, StringComparer.Ordinal) };
			}
			return (new TextDecisionTable { Kinds = kinds }, null);
		}
	}
}
