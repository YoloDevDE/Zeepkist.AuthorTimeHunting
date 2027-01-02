using System;
using System.Collections.Generic;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Gamemodes;
using UnityEngine;
using ZeepSDK.Chat;

namespace AuthorTimeHunting.Developer;

/// <summary>What a multiplayer hunt writes for everyone in the lobby, made up and only on this PC.</summary>
public static class SampleChat
{
	private static readonly Color32 _heading = new(214, 150, 236, 255);

	private static readonly Color32 _first = new(0, 255, 128, 255);

	private static readonly Color32 _second = new(255, 150, 200, 255);

	private static bool _shown;

	/// <summary>The server message a player without ATH sees all the time. ATH hides it for its own players by its mark.</summary>
	public static void ShowServerMessage()
	{
		CommunityMessage message = new()
		{
			Goal = HuntMedal.Author,
			TargetTime = 42.345d,
			TeamScore = 8,
			LevelNumber = 16,
			Clock = TimeSpan.FromMinutes(42),
			HasSkipMedal = true,
			SkipMedal = HuntMedal.Gold,
			SkipTime = 45.1d,
			Golds = 2,
		};

		_shown = true;
		Write(message.WriteBrief().Replace(CommunityMessage.LevelChatMark, ""));
	}

	/// <summary>Takes the made-up one away. A real one of the lobby stays.</summary>
	public static void HideServerMessage()
	{
		if (!_shown)
		{
			return;
		}

		_shown = false;
		Write("");
	}

	/// <summary>A level's first medal, and the end of a hunt with its podium.</summary>
	public static void WriteChat()
	{
		string medal = CommunityMessage.MedalSprite(HuntMedal.Author);
		List<string> end =
		[
			ChatTable.Heading(_heading, "HUNT OVER", "12 levels"), ChatTable.Place(1, Name("You", _first), "9"),
			ChatTable.Place(2, Name("Opponent", _second), "7"),
		];

		ChatApi.AddLocalMessage(medal + " " + Name("You", _first) + ChatTable.LineBreak + "30 s to snipe");
		ChatApi.AddLocalMessage(string.Join(ChatTable.LineBreak, end));
	}

	private static string Name(string name, Color32 color)
	{
		return $"<b>{CommunityMessage.Tinted(color, name)}</b>";
	}

	private static void Write(string text)
	{
		PlayerManager manager = PlayerManager.Instance;

		if (manager == null || manager.currentMaster == null || manager.currentMaster.OnlineGameplayUI == null)
		{
			return;
		}

		manager.currentMaster.OnlineGameplayUI.SetServerMessageText(text, UnityEngine.Color.white);
	}
}
