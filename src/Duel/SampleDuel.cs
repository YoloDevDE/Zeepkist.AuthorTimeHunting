using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Trophies;
using UnityEngine;
using ZeepkistClient;

namespace AuthorTimeHunting.Duel;

/// <summary>A made-up duel for the Duel Progress in the HUD Editor and the Animation Test, which plays its events on it.</summary>
public class SampleDuel
{
	public const string Opponent = "Opponent";

	/// <summary>How many targets win it.</summary>
	public const int EndTargets = 5;

	private const int _lives = 3;

	/// <summary>The opponent has lost one already.</summary>
	private const int _rivalLives = _lives - 1;

	private const int _gainedMs = 60000;

	/// <summary>The opponent's made-up chat color.</summary>
	public static readonly Color32 OpponentColor = new(255, 150, 70, 255);

	/// <summary>The rules it is played by.</summary>
	public static readonly RunSettings Rules = new()
	{
		Duel = true, DurationMs = 900000, EndTargets = EndTargets, Lives = _lives,
	};

	private bool _gone;

	private DuelScore _own;

	private DuelScore _rival;

	public SampleDuel()
	{
		Reset();
	}

	public static void Catch(DuelScore score, HuntCard card)
	{
		score.Cards = card.Id;
	}

	public static void FinishFaster(DuelScore score)
	{
		score.BestSeconds = score.BestSeconds > 1f ? score.BestSeconds - 0.42f : 34.5f;
		score.Activity = DuelActivity.Finished;
	}

	public static void GainTime(DuelScore score)
	{
		score.SpentMs = Mathf.Max(0, score.SpentMs - _gainedMs);
	}

	/// <summary>The same for a player who is invited.</summary>
	public static DuelLobbyView GuestLobby(RunSettings rules)
	{
		return new DuelLobbyView
		{
			Headline = $"{Opponent} wants a duel",
			Rules = rules,
			RuleCode = Plugin.Instance.Services.Gamemodes.CodeOf(rules),
			Status = $"{Opponent} is looking for an opponent.",
		};
	}

	/// <summary>A duel lobby as its host sees it, with a player in every state.</summary>
	public static DuelLobbyView HostLobby(RunSettings rules)
	{
		return new DuelLobbyView
		{
			IsHost = true,
			Headline = "Who do you play against?",
			Rules = rules,
			RuleCode = Plugin.Instance.Services.Gamemodes.CodeOf(rules),
			Status = "Pick your opponent, 2 players are ready.",
			Guests =
			[
				Guest(Opponent, DuelGuestState.Ready), Guest("Someone New", DuelGuestState.Ready),
				Guest("New Reader", DuelGuestState.Reading), Guest("A Hunter", DuelGuestState.Busy),
				Guest("Early Bird", DuelGuestState.Connecting), Guest("Old Friend", DuelGuestState.OtherVersion),
				Guest("Just Racing", DuelGuestState.NoAth),
			],
		};
	}

	/// <summary>After the last life but one it gets one back, so a life can be lost again.</summary>
	public static void LoseLife(DuelScore score)
	{
		score.Lives = score.Lives > 1 ? score.Lives - 1 : _rivalLives;
		Skip(score, SkipKind.Life);
	}

	public static void NextLevel(DuelScore score)
	{
		score.Level++;
		score.LevelName = $"Level {score.Level}";
		score.LevelMs = 0;
		score.Attempt = 1;
		score.BestSeconds = 0f;
		score.HasTarget = false;
		score.Cards = null;
		score.Activity = DuelActivity.Driving;
	}

	/// <summary>The recap of both, the player ahead.</summary>
	public static DuelRecapView Recap()
	{
		RunRecord own = Record(ZeepkistNetwork.LocalPlayer?.GetTaggedUsername() ?? "You", 5, 1, 24.318d);
		RunRecord rival = Record(Opponent, 3, 2, 24.901d);

		return new DuelRecapView(DuelResult.Won, $"You 5 - {Opponent} 3", $"Back to {Opponent}'s Lobby", own, rival)
		{
			OwnColor = PlayerManager.Instance.GetChatColor(), RivalColor = OpponentColor,
		};
	}

	public static void Skip(DuelScore score, SkipKind kind)
	{
		Leave(score, kind);
		NextLevel(score);
	}

	public static void StartAttempt(DuelScore score)
	{
		score.Attempt++;
		score.Activity = DuelActivity.Driving;
	}

	/// <summary>Takes the level. After the last target the count starts over, so the bar can fill again.</summary>
	public static void TakeLevel(DuelScore score)
	{
		if (score.Targets >= EndTargets)
		{
			score.Targets = 0;
			score.Past.Clear();
			score.PastMs.Clear();
			score.SpentMs = score.LevelMs;
		}

		score.Targets++;
		Leave(score, SkipKind.Author);
		score.HasTarget = true;
		score.Activity = DuelActivity.Finished;
		score.BestSeconds = 29.87f;
	}

	/// <summary>The player first, as in a real duel.</summary>
	public List<DuelEntry> Entries()
	{
		string name = ZeepkistNetwork.LocalPlayer?.GetTaggedUsername() ?? "You";

		return
		[
			new DuelEntry(name, PlayerManager.Instance.GetChatColor(), _own, true, false) { IsHost = true },
			new DuelEntry(Opponent, OpponentColor, _rival, false, _gone),
		];
	}

	/// <summary>The guest is done and goes back to the host's lobby.</summary>
	public DuelWaitView GoingBack()
	{
		DuelWaitView view = Wait();

		view.GoesBack = true;

		return view;
	}

	public void Leave()
	{
		_gone = true;
	}

	public void Own(Action<DuelScore> change)
	{
		change(_own);
	}

	public void Reset()
	{
		_gone = false;
		_own = new DuelScore
		{
			Targets = 3,
			Level = 5,
			Past = [SkipKind.Author, SkipKind.Gold, SkipKind.Author, SkipKind.Author],
			PastMs = [74000, 121000, 38000, 91000],
			LevelName = "Your Level",
			Activity = DuelActivity.Driving,
			Attempt = 2,
			LevelMs = 48000,
			SpentMs = 372000,
			Lives = _lives,
		};
		_rival = new DuelScore
		{
			Targets = 2,
			Level = 4,
			Past = [SkipKind.Author, SkipKind.Life, SkipKind.Author],
			PastMs = [52000, 88000, 41000],
			LevelName = "Their Level",
			Activity = DuelActivity.Finished,
			Attempt = 7,
			BestSeconds = 31.42f,
			LevelMs = 215000,
			SpentMs = 396000,
			Lives = _rivalLives,
		};
	}

	/// <summary>The opponent does something. Returns what a real duel would say about it, or null.</summary>
	public string Rival(Action<DuelScore> change)
	{
		DuelScore before = _rival.Copy();

		_gone = false;
		change(_rival);

		return DuelNews.Of(Opponent, before, _rival);
	}

	/// <summary>Lets the clocks run on, but for a player who pauses, loads or left.</summary>
	public void Tick()
	{
		int milliseconds = Mathf.RoundToInt(Time.unscaledDeltaTime * 1000f);

		Run(_own, milliseconds);

		if (_gone)
		{
			return;
		}

		Run(_rival, milliseconds);
	}

	/// <summary>The opponent as who is done first sees them.</summary>
	public DuelWaitView Wait()
	{
		return new DuelWaitView
		{
			Rival = new DuelEntry(Opponent, OpponentColor, _rival, false, false),
			Count = $"{_rival.Targets} / {EndTargets}",
			Share = (float)_rival.Targets / EndTargets,
			Status = $"You have 3. {Opponent} has 4:12 left.",
			CanSpectate = true,
		};
	}

	private static DuelLobbyGuest Guest(string name, DuelGuestState state)
	{
		return new DuelLobbyGuest(new DuelRival(0UL, name, OpponentColor)) { Answer = state };
	}

	/// <summary>The level is through, and what it took stays on the timeline.</summary>
	private static void Leave(DuelScore score, SkipKind kind)
	{
		score.Past.Add(kind);
		score.PastMs.Add(kind == SkipKind.Broken ? 0 : score.LevelMs);
	}

	private static RunLevelRecord LevelOf(int number, bool taken, double best)
	{
		return new RunLevelRecord
		{
			Uid = $"sample-{number}",
			Name = $"Level {number}",
			Author = "Someone",
			Status = taken ? "Completed" : "Failed",
			Attempts = taken ? 4 : 9,
			DurationMs = 95000d,
			AuthorTime = 25d,
			TargetTime = 25d,
			GoldTime = 27d,
			SkipTime = 27d,
			PersonalBest = taken ? best + number % 2 : -1d,
			Medal = taken ? nameof(HuntMedal.Author) : null,
		};
	}

	private static RunRecord Record(string name, int targets, int lost, double best)
	{
		return new RunRecord
		{
			EndedAt = DateTime.Now,
			PlayerName = name,
			Gamemode = "Test Duel",
			LevelsPlayed = targets + lost,
			AuthorMedals = targets,
			Penalties = lost,
			TotalAttempts = targets * 4 + lost * 9,
			DurationMs = 900000d,
			DrivenMs = 742000d,
			Goal = nameof(HuntMedal.Author),
			SkipMedal = nameof(HuntMedal.Gold),
			Levels = Enumerable.Range(1, targets + lost).Select(number => LevelOf(number, number <= targets, best)).ToList(),
			Awards = TrophyCatalog.All.Where(kind => kind.Tier != TrophyTier.Stats)
				.Take(targets * 2)
				.Select(kind => new RunAwardRecord { Title = kind.Title, Value = "1", Caption = "", Detail = "" })
				.ToList(),
		};
	}

	private static void Run(DuelScore score, int milliseconds)
	{
		if (score.Activity is DuelActivity.Paused or DuelActivity.Loading or DuelActivity.Done)
		{
			return;
		}

		score.SpentMs += milliseconds;
		score.LevelMs += milliseconds;
	}
}
