using System;
using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.Community;

/// <summary>
///     Tells single players what the hunt is, in private messages only they get: a welcome when they join, and the
///     rules when they type <c>!ath</c> or <c>!info</c>. The host can get a copy of each, marked [Debug].
/// </summary>
public class CommunityInfo : IDisposable
{
	private const string _chatName = "ATH";

	private static readonly string[] _commands = ["!ath", "!info"];

	private static readonly Color32 _text = Color.HudStyle.Text.Default;

	private static readonly Color32 _dim = Color.HudStyle.Text.Muted;

	private readonly CommunityCtx _ctx;

	public CommunityInfo(CommunityCtx ctx)
	{
		_ctx = ctx;
		ZeepkistNetwork.ChatMessageReceived += OnChatMessage;
	}

	public void Dispose()
	{
		ZeepkistNetwork.ChatMessageReceived -= OnChatMessage;
	}

	/// <summary>What runs, where the team or the player stands, and how to ask for more.</summary>
	public void Welcome(ZeepkistNetworkPlayer player)
	{
		if (!_ctx.Counts(player.SteamID))
		{
			Whisper(player,
				$"A hunt of {GamemodeRules.Teams(_ctx.Settings).ToLowerInvariant()} is running and has no place left. "
				+ $"You can drive along, but your times do not count - {Clock()}");
			return;
		}

		if (_ctx.Settings.HasTeams)
		{
			Whisper(player, $"<b>Team Medal Hunt</b> - {GamemodeRules.Teams(_ctx.Settings).ToLowerInvariant()} hunt the "
			                + $"{Medal(_ctx.Settings.Goal)}{Within()}. The faster your medal on a level, the more points for your team.");
			Whisper(player, $"You are on {_ctx.TeamTag(player.SteamID)}with <b>{_ctx.PointsOf(player.SteamID)}</b> points so far "
			                + $"- {Clock()}");
			Whisper(player, $"Type <b>{_commands[0]}</b> for the rules");
			return;
		}

		if (_ctx.Settings.ScoresPoints)
		{
			Whisper(player, $"<b>Free4All</b> - every player hunts the {Medal(_ctx.Settings.Goal)} for themselves"
			                + $"{Within()}. The faster your medal on a level, the more points.");
			Whisper(player, $"You have <b>{_ctx.PointsOf(player.SteamID)}</b> points so far - {Clock()}");
			Whisper(player, $"Type <b>{_commands[0]}</b> for the rules");
			return;
		}

		Whisper(player, $"<b>Community Medal Hunt</b> - the whole lobby hunts the {Medal(_ctx.Settings.Goal)} "
		                + $"on as many levels as it can{Within()}. One medal takes the level for the whole team.");
		Whisper(player,
			$"The team has taken <b>{_ctx.TeamScore}</b> {UiNumbers.Noun(_ctx.TeamScore, "level")} so far - {Clock()}");
		Whisper(player, $"Type <b>{_commands[0]}</b> for the rules");
	}

	/// <summary>Every rule of this hunt, one per message.</summary>
	public void Rules(ZeepkistNetworkPlayer player)
	{
		foreach (string rule in RuleLines())
		{
			Whisper(player, rule);
		}
	}

	/// <summary>A medal as its sprite and label, the way every chat line about a medal names it.</summary>
	private static string Medal(HuntMedal medal)
	{
		return $"{CommunityMessage.MedalSprite(medal)} <b>{RunSettings.LabelOf(medal)}</b>";
	}

	/// <summary>The message without its tags and spaces, in lower case: what a player typed.</summary>
	private static string Typed(string message)
	{
		return RichText.Plain(message).ToLowerInvariant();
	}

	/// <summary>
	///     Sends <paramref name="text" /> to <paramref name="player" /> alone. With Debug Whispers on, the host gets the
	///     same through the server, so it also shows the message went out.
	/// </summary>
	private static void Whisper(ZeepkistNetworkPlayer player, string text)
	{
		string tinted = CommunityMessage.Tinted(_text, text);

		ZeepkistNetwork.SendCustomChatMessage(false, player.SteamID, tinted, _chatName);

		ZeepkistNetworkPlayer host = ZeepkistNetwork.LocalPlayer;

		if (!Plugin.Instance.MyConfig.DebugWhispers.Value || host == null || host.SteamID == player.SteamID)
		{
			return;
		}

		string copy = $"[Debug] → {player.GetTaggedUsername()}: {text}";
		ZeepkistNetwork.SendCustomChatMessage(false, host.SteamID, CommunityMessage.Tinted(_dim, copy), _chatName);
	}

	private void OnChatMessage(ZeepkistChatMessage message)
	{
		if (message.Player == null || message.Message == null)
		{
			return;
		}

		if (Array.IndexOf(_commands, Typed(message.Message)) < 0)
		{
			return;
		}

		Rules(message.Player);
	}

	/// <summary>" within 60 minutes", or nothing on a hunt without a clock.</summary>
	private string Within()
	{
		return _ctx.Settings.Timed ? $" within {_ctx.Settings.DurationMs / 60000} minutes" : "";
	}

	/// <summary>"23:05 left", or on a hunt without a clock "12:40 played".</summary>
	private string Clock()
	{
		string time = $"<b>{CommunityMessage.Short(_ctx.Clock)}</b>";

		return _ctx.Settings.Timed ? $"{time} left" : $"{time} played";
	}

	private List<string> RuleLines()
	{
		RunSettings settings = _ctx.Settings;
		List<string> lines =
		[
			ScoreRule(),
			AdvanceRule(),
			SkipRule()
		];

		if (settings.Timed && settings.TargetBonusMs > 0)
		{
			lines.Add($"The {RunSettings.NameOf(settings.BonusMedal)} on a level puts "
			          + $"{settings.TargetBonusMs / 1000} s back on the clock.");
		}

		if (settings.Timed && settings.Overtime)
		{
			lines.Add("When the clock runs out, everyone has the time of one more target run left to still take it.");
		}

		if (Plugin.Instance.MyConfig.EnableVoteSkip.Value)
		{
			lines.Add("Everyone can vote to skip a level: type <b>/voteskip</b>, or press Vote Skip if you have the ATH mod. "
			          + $"It takes {CommunityBroadcast.VotePercent}% of the lobby.");
		}

		lines.Add(EndRule());

		return lines;
	}

	private string ScoreRule()
	{
		RunSettings settings = _ctx.Settings;

		if (!settings.ScoresPoints)
		{
			return $"Drive under the {Medal(settings.Goal)} time. Each player who does gets a medal, and one medal "
			       + "takes the level for the team. Your medals are your points on the leaderboard.";
		}

		return $"Drive under the {Medal(settings.Goal)} time. When the level ends, every medal scores by its time: "
		       + $"{TableText()}. {(settings.HasTeams ? "The points of a team add up. " : "")}The most points win; on a tie, whoever got there first.";
	}

	private string TableText()
	{
		if (_ctx.Settings.Points == PointTable.ByCount)
		{
			return "the fastest gets as many as the level has medals, each place after one less";
		}

		return "10, 8, 6, 5, 4, 3, 2, then 1 each";
	}

	private string AdvanceRule()
	{
		RunSettings settings = _ctx.Settings;

		switch (settings.Advance)
		{
			case LevelAdvance.SnipeWindow when settings.SnipeSeconds == 0:
				return "The first medal ends the level, then the next one comes.";
			case LevelAdvance.SnipeWindow:
				return $"Once someone has it, everyone else has {settings.SnipeSeconds} s to snipe it - then the next "
				       + "level comes.";
			case LevelAdvance.FixedTimer:
				return $"Every level runs {settings.LevelMinutes} minutes.";
			case LevelAdvance.Quota:
				return $"The next level comes once {QuotaText()}{LevelLimitText()}.";
			default:
				return "The next level comes when the host or a vote skips.";
		}
	}

	private string QuotaText()
	{
		RunSettings settings = _ctx.Settings;

		if (settings.QuotaPlayers > 0)
		{
			return $"{settings.QuotaPlayers} players have it";
		}

		return $"{settings.QuotaPercent}% of the lobby have it";
	}

	private string LevelLimitText()
	{
		return _ctx.Settings.LevelMinutes > 0 ? $" or after {_ctx.Settings.LevelMinutes} minutes" : "";
	}

	private string SkipRule()
	{
		RunSettings settings = _ctx.Settings;

		if (!settings.Timed)
		{
			return "A skip costs nothing.";
		}

		string free = settings.HasSkipMedal ? $"a free Consolation Skip if the team has the {settings.SkipName}, then " : "";

		return $"A skip without the target is {free}one of {_ctx.FreeSkips} free skips left, then "
		       + $"{PenaltyText.Long(settings)} off the clock.";
	}

	private string EndRule()
	{
		RunSettings settings = _ctx.Settings;

		if (settings.EndTargets > 0 && settings.EndLevels > 0)
		{
			return
				$"The hunt ends after {settings.EndTargets} {UiNumbers.Noun(settings.EndTargets, "level")} taken or {settings.EndLevels} played{ClockEnd()}, "
				+ "whichever comes first.";
		}

		if (settings.EndTargets > 0)
		{
			return $"The hunt ends after {settings.EndTargets} {UiNumbers.Noun(settings.EndTargets, "level")} taken{ClockEnd()}.";
		}

		if (settings.EndLevels > 0)
		{
			return $"The hunt ends after {settings.EndLevels} {UiNumbers.Noun(settings.EndLevels, "level")}{ClockEnd()}.";
		}

		return settings.Timed ? "The hunt ends when the clock runs out." : "The hunt ends when the host stops it.";
	}

	private string ClockEnd()
	{
		return _ctx.Settings.Timed ? " or when the clock runs out" : "";
	}
}
