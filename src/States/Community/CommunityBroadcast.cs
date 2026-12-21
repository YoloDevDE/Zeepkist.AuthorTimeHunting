using System;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepSDK.Chat;

namespace AuthorTimeHunting.States.Community;

/// <summary>
///     Everything a Community Medal Hunt tells the lobby through the game's own UI, so players without the mod see
///     it too: the server message, the leaderboard's points and the chat.
/// </summary>
public class CommunityBroadcast
{
	private const string _chatName = "ATH";

	private readonly CommunityCtx _ctx;

	/// <summary>The server message last sent. Each one is a chat command, so an unchanged one is not sent again.</summary>
	private string _lastMessage;

	public CommunityBroadcast(CommunityCtx ctx)
	{
		_ctx = ctx;
	}

	/// <summary>Sorts the leaderboard by points and sets every player's points to zero.</summary>
	public void Open()
	{
		ZeepkistNetwork.CustomLeaderBoard_SetSmallLeaderboardSortingMethod(true);

		foreach (ZeepkistNetworkPlayer player in ZeepkistNetwork.PlayerList)
		{
			ZeepkistNetwork.CustomLeaderBoard_SetPlayerChampionshipPoints(player.SteamID, 0, 0, false);
		}

		Chat($"Community Medal Hunt: take the {RunSettings.NameOf(_ctx.Settings.Goal)} on as many levels as you can "
		     + $"in {_ctx.Settings.DurationMinutes} minutes. Every medal counts for the team.");
	}

	/// <summary>Takes the hunt's message down and gives the leaderboard its own sorting back.</summary>
	public void Close()
	{
		if (!ZeepkistNetwork.IsMasterClient)
		{
			return;
		}

		ZeepkistNetwork.CustomLeaderBoard_SetSmallLeaderboardSortingMethod(false);
		SendServerMessage("/servermessage remove");
	}

	/// <summary>Sends the server message again if anything on it has changed.</summary>
	public void Refresh()
	{
		CommunityMessage message = new()
		{
			Goal = _ctx.LevelGoal,
			TargetTime = _ctx.TargetTime,
			TeamScore = _ctx.TeamScore,
			Clock = _ctx.Remaining,
			Snipe = _ctx.SnipeRemaining,
			NextLevel = TimeToNextLevel(),
			Paused = _ctx.Paused
		};

		ShowMessage(message.Write());
	}

	public void LevelStarted()
	{
		Chat($"Level {_ctx.LevelCount}: {_ctx.LevelName} - {RunSettings.LabelOf(_ctx.LevelGoal)} "
		     + TimeFormatter.FormatTime(_ctx.TargetTime));
	}

	/// <summary>Puts the medal on the leaderboard and says so. The first one of a snipe window opens it.</summary>
	public void MedalTaken(CommunityScore score, bool opensSnipe)
	{
		ZeepkistNetwork.CustomLeaderBoard_SetPlayerChampionshipPoints(score.SteamId, score.Medals, 1, true);

		string medal = RunSettings.LabelOf(_ctx.LevelGoal);

		if (opensSnipe)
		{
			Chat($"{score.Name} got the {medal} - {_ctx.Settings.SnipeSeconds} s to snipe");
			return;
		}

		Chat($"{score.Name} got the {medal} ({score.Medals} total)");
	}

	public void NextLevel()
	{
		Chat("Next level");
	}

	public void Broken()
	{
		Chat("The host wrote this level off as broken - its time goes back on the clock");
	}

	public void PauseChanged()
	{
		Chat(_ctx.Paused ? "The host paused the clock" : "The clock runs again");
	}

	public void Over()
	{
		CommunityScore winner = _ctx.Winner;
		string result = winner == null ? "nobody took a medal" : $"{winner.Name} wins with {winner.Medals}";

		Chat($"Hunt over - {result}. Team score: {_ctx.TeamScore}");
		ShowMessage(new CommunityMessage { Result = result, TeamScore = _ctx.TeamScore }.Write());
	}

	private static void Chat(string message)
	{
		ZeepkistNetwork.SendCustomChatMessage(true, 0, message, _chatName);
	}

	private static void SendServerMessage(string command)
	{
		if (!GameStateObserver.IsInOnlineLobby)
		{
			return;
		}

		ChatApi.SendMessage(command);
	}

	/// <summary>When the next level comes on a fixed timer or a quota; a snipe window has no such time.</summary>
	private TimeSpan? TimeToNextLevel()
	{
		if (_ctx.Settings.Advance == LevelAdvance.SnipeWindow)
		{
			return null;
		}

		return _ctx.LevelRemaining;
	}

	private void ShowMessage(string message)
	{
		if (message == _lastMessage)
		{
			return;
		}

		_lastMessage = message;
		SendServerMessage($"/servermessage white 0 {message}");
	}
}
