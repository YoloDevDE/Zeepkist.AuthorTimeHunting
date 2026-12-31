using System;
using System.Collections.Generic;
using AuthorTimeHunting.Cards;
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

	private const int _penaltyMs = 120000;

	private const int _gainedMs = 60000;

	private DuelScore _own;

	private bool _gone;

	private DuelScore _rival;

	public SampleDuel()
	{
		Reset();
	}

	public void Reset()
	{
		_gone = false;
		_own = new DuelScore
		{
			Targets = 3,
			Level = 4,
			LevelName = "Your Level",
			Activity = DuelActivity.Driving,
			Attempt = 2,
			LevelMs = 48000,
			SpentMs = 372000,
			FreeSkips = 3
		};
		_rival = new DuelScore
		{
			Targets = 2,
			Level = 3,
			LevelName = "Their Level",
			Activity = DuelActivity.Finished,
			Attempt = 7,
			BestSeconds = 31.42f,
			LevelMs = 215000,
			SpentMs = 368000,
			FreeSkips = 2,
			Penalties = 1
		};
	}

	/// <summary>The player first, as in a real duel.</summary>
	public List<DuelEntry> Entries()
	{
		string name = ZeepkistNetwork.LocalPlayer?.GetTaggedUsername() ?? "You";

		return [new DuelEntry(name, _own, true, false), new DuelEntry(Opponent, _rival, false, _gone)];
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

	/// <summary>The opponent does something. Returns what a real duel would say about it, or null.</summary>
	public string Rival(Action<DuelScore> change)
	{
		DuelScore before = _rival.Copy();

		_gone = false;
		change(_rival);

		return DuelNews.Of(Opponent, before, _rival);
	}

	public void Own(Action<DuelScore> change)
	{
		change(_own);
	}

	public void Leave()
	{
		_gone = true;
	}

	/// <summary>Takes the level. After the last target the count starts over, so the bar can fill again.</summary>
	public static void TakeLevel(DuelScore score)
	{
		score.Targets = score.Targets >= EndTargets ? 1 : score.Targets + 1;
		score.HasTarget = true;
		score.Activity = DuelActivity.Finished;
		score.BestSeconds = 29.87f;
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

	public static void FinishFaster(DuelScore score)
	{
		score.BestSeconds = score.BestSeconds > 1f ? score.BestSeconds - 0.42f : 34.5f;
		score.Activity = DuelActivity.Finished;
	}

	public static void StartAttempt(DuelScore score)
	{
		score.Attempt++;
		score.Activity = DuelActivity.Driving;
	}

	public static void SkipFree(DuelScore score)
	{
		score.FreeSkips = Mathf.Max(0, score.FreeSkips - 1);
		NextLevel(score);
	}

	public static void SkipPaid(DuelScore score)
	{
		score.Penalties++;
		score.SpentMs += _penaltyMs;
		NextLevel(score);
	}

	public static void GainTime(DuelScore score)
	{
		score.SpentMs = Mathf.Max(0, score.SpentMs - _gainedMs);
	}

	public static void GetLives(DuelScore score)
	{
		score.Lives = score.Lives > 0 ? score.Lives : _lives;
	}

	public static void LoseLife(DuelScore score)
	{
		score.Lives--;
		NextLevel(score);
	}

	public static void Catch(DuelScore score, HuntCard card)
	{
		score.Cards = card.Name;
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
