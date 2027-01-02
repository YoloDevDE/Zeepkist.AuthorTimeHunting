using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Util;
using Newtonsoft.Json;

namespace AuthorTimeHunting.Duel;

/// <summary>One message between two players of a duel, sent as JSON.</summary>
public class DuelMessage
{
	private static readonly JsonSerializerSettings _format = new() { DefaultValueHandling = DefaultValueHandling.Ignore };

	public DuelMessageKind Kind { get; set; }

	/// <summary>An invitation or a challenge: the ATH it comes from. Another version may read the rules differently.</summary>
	public string Version { get; set; }

	/// <summary>An invitation or a challenge.</summary>
	public string RuleCode { get; set; }

	/// <summary>A challenge, or the question for a restart: the levels everyone plays, in their order.</summary>
	public List<LevelItem> Levels { get; set; }

	/// <summary>A score only.</summary>
	public DuelScore Score { get; set; }

	/// <summary>What a question or its answer is about.</summary>
	public DuelAsk Ask { get; set; }

	/// <summary>An answer, or the end of an invitation: whether the duel is on.</summary>
	public bool Agrees { get; set; }

	/// <summary>The answer to an invitation only.</summary>
	public DuelGuestState State { get; set; }

	/// <summary>A thrown card only: its id.</summary>
	public string Card { get; set; }

	/// <summary>The question for a broken level only: which one.</summary>
	public string LevelUid { get; set; }

	/// <summary>A report only.</summary>
	public RunRecord Report { get; set; }

	/// <summary>A chat line only.</summary>
	public string Line { get; set; }

	/// <summary>How often the duel was started over. What was said before the last restart no longer counts.</summary>
	public int Round { get; set; }

	/// <summary>The message <paramref name="text" /> holds, or null when it is none.</summary>
	public static DuelMessage Read(string text)
	{
		try
		{
			return JsonConvert.DeserializeObject<DuelMessage>(text, _format);
		}
		catch (JsonException e)
		{
			Logger.LogWarning($"DuelMessage: A message makes no sense: {e.Message}");
			return null;
		}
	}

	public string Write()
	{
		return JsonConvert.SerializeObject(this, _format);
	}
}
