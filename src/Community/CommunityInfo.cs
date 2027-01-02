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

	private static readonly Color32 _brand = Color.HudZeepkist.Medal.AuthorText;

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

	/// <summary>Every rule of this hunt, one per message.</summary>
	public void Rules(ZeepkistNetworkPlayer player)
	{
		foreach (string rule in RuleLines())
		{
			Whisper(player, rule);
		}
	}

	/// <summary>What runs, where the team or the player stands, and how to ask for more.</summary>
	public void Welcome(ZeepkistNetworkPlayer player)
	{
		if (!_ctx.Counts(player.SteamID))
		{
			string full =
				$"{GamemodeRules.Teams(_ctx.Settings)}, no place left. You can drive along, but your times do not count.";
			Whisper(player, ChatTable.Heading(_brand, "HUNT IS FULL", ClockText()) + ChatTable.LineBreak + full);
			return;
		}

		Whisper(player, string.Join(ChatTable.LineBreak, WelcomeLines(player.SteamID)));
	}

	/// <summary>A medal as its sprite and label, the way every chat line about a medal names it.</summary>
	private static string Medal(HuntMedal medal)
	{
		return $"{CommunityMessage.MedalSprite(medal)} <b>{RunSettings.LabelOf(medal)}</b>";
	}

	/// <summary>A rule under its name.</summary>
	private static string Rule(string name, string text)
	{
		return $"<b>{CommunityMessage.Tinted(_brand, name)}</b>{ChatTable.LineBreak}{text}";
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

	private string ClockEnd()
	{
		return _ctx.Settings.Timed ? " or when the clock runs out" : "";
	}

	/// <summary>"23:05 left", or on a hunt without a clock "12:40 played".</summary>
	private string ClockText()
	{
		string time = CommunityMessage.Short(_ctx.Clock);

		return _ctx.Settings.Timed ? $"{time} left" : $"{time} played";
	}

	private string EndRule()
	{
		RunSettings settings = _ctx.Settings;

		if (settings.EndTargets > 0 && settings.EndLevels > 0)
		{
			return
				$"The hunt ends after {settings.EndTargets} {UiNumbers.Noun(settings.EndTargets, "level")} taken or {settings.EndLevels} played{ClockEnd()}, " +
				"whichever comes first.";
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

	private List<string> RuleLines()
	{
		RunSettings settings = _ctx.Settings;
		List<string> lines =
		[
			Rule("GOAL", ScoreRule()), Rule("NEXT LEVEL", UiCardText.Plain(GamemodeRules.Advance(settings))),
			Rule("SKIP", SkipRule()),
		];

		if (settings.Timed && settings.TargetBonusMs > 0)
		{
			lines.Add(
				Rule(
					"BONUS",
					$"The {RunSettings.NameOf(settings.BonusMedal)} on a level puts " +
					$"{settings.TargetBonusMs / 1000} s back on the clock."
				)
			);
		}

		if (settings.Timed && settings.Overtime)
		{
			lines.Add(Rule("OVERTIME", "When the clock runs out, it lasts until the last one to start has had the target time."));
		}

		if (Plugin.Instance.MyConfig.EnableVoteSkip.Value)
		{
			lines.Add(Rule("VOTES", VoteRule()));
		}

		lines.Add(Rule("END", EndRule()));

		return lines;
	}

	private string ScoreRule()
	{
		RunSettings settings = _ctx.Settings;

		if (!settings.ScoresPoints)
		{
			return $"Drive under the {Medal(settings.Goal)} time. Each player who does gets a medal, and one medal " +
			       "takes the level for the team. Your medals are your points on the leaderboard.";
		}

		return $"Drive under the {Medal(settings.Goal)} time. When the level ends, every medal scores by its time: " +
		       $"{TableText()}. {(settings.HasTeams ? "The points of a team add up. " : "")}The most points win; on a tie, whoever got there first.";
	}

	private string SkipRule()
	{
		RunSettings settings = _ctx.Settings;

		if (!settings.Timed)
		{
			return "A skip costs nothing.";
		}

		string free = settings.HasSkipMedal ? $"a free Consolation Skip if the team has the {settings.SkipName}, then " : "";

		return $"A skip without the target is {free}one of {_ctx.FreeSkips} free skips left, then " +
		       $"{PenaltyText.Long(settings)} off the clock.";
	}

	private string TableText()
	{
		if (_ctx.Settings.Points == PointTable.ByCount)
		{
			return "the fastest gets as many as the level has medals, each place after one less";
		}

		return "10, 8, 6, 5, 4, 3, 2, then 1 each";
	}

	private string VoteRule()
	{
		string rule = UiCardText.Plain(GamemodeRules.VoteSkip(_ctx.Settings));

		if (!_ctx.Settings.VoteSkip)
		{
			return rule;
		}

		return $"{rule} Type <b>/voteskip</b>, or press Vote Skip if you have the ATH mod. " +
		       $"It takes {CommunityBroadcast.VotePercent}% of the lobby.";
	}

	/// <summary>The gamemode and its clock, the goal, and where the team or the player stands.</summary>
	private List<string> WelcomeLines(ulong steamId)
	{
		string goal = $"Take the {Medal(_ctx.Settings.Goal)} on every level";
		string hint = CommunityMessage.Tinted(_dim, $"Type <b>{_commands[0]}</b> for the rules");

		if (_ctx.Settings.HasTeams)
		{
			return
			[
				ChatTable.Heading(_brand, "TEAM MEDAL HUNT", ClockText()), goal,
				ChatTable.Row($"Your team {_ctx.TeamTag(steamId)}", $"<b>{_ctx.PointsOf(steamId)}</b> points"), hint,
			];
		}

		if (_ctx.Settings.ScoresPoints)
		{
			return
			[
				ChatTable.Heading(_brand, "FREE4ALL", ClockText()), goal,
				ChatTable.Row("You have", $"<b>{_ctx.PointsOf(steamId)}</b> points"), hint,
			];
		}

		return
		[
			ChatTable.Heading(_brand, "COMMUNITY MEDAL HUNT", ClockText()), goal,
			ChatTable.Row("The team has", $"<b>{_ctx.TeamScore}</b> {UiNumbers.Noun(_ctx.TeamScore, "level")}"), hint,
		];
	}
}
