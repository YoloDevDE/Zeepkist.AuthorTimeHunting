using System;
using System.Linq;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Community;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.States.Ath.States;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     What Hunt Debug does to the running hunt. It never plays anything itself: it changes a value, and the hunt finds out
///     the way it always does. In a multiplayer hunt only the host can, and only the clock and the level. Never in a duel, as
///     both hunts would drift apart. A hunt it touched stays out of the history.
/// </summary>
public class HuntDebug(ModServices services)
{
	/// <summary>How long before a mark the clock is set, so the hunt is seen getting there.</summary>
	private const int _leadMs = 3000;

	/// <summary>How much faster than a medal a given time is, and how much slower one without any.</summary>
	private const double _faster = 0.99d;

	private const double _slower = 1.05d;

	/// <summary>The player's own hunt while it can be changed, or null.</summary>
	public AthCtx Ctx => Run?.Ctx;

	public string Name => Run?.Gamemode?.DisplayName ?? (Lobby == null ? null : "Multiplayer hunt");

	public int LevelNumber => Ctx?.LevelNumber ?? Lobby?.Ctx.LevelCount ?? 0;

	public bool CanChange => Run != null || Lobby != null;

	/// <summary>Whether there is a clock to set, which overtime and a hunt without any time limit have not.</summary>
	public bool CanSetClock
	{
		get
		{
			if (Run != null)
			{
				return !Ctx.Overtime && (Ctx.Settings.Timed || Ctx.CountsLevelDown);
			}

			return Lobby != null && Lobby.Ctx.Settings.Timed && !Lobby.Ctx.Overtime;
		}
	}

	public TimeSpan Clock => Ctx?.GetHudTime() ?? Lobby?.Ctx.Clock ?? TimeSpan.Zero;

	/// <summary>Whether an attempt is being driven that can be given a time.</summary>
	public bool CanFinish => Run?.CurrentLeafState is StateAthWaitingForFinish;

	public bool HasAttemptLimit => CanFinish && Ctx.LevelRules.AttemptLimit > 0;

	public bool HasLives => Ctx?.Settings.LifeCount > 0;

	public bool HasFreeSkips => Ctx?.FreeSkipsLeft != null;

	public bool HasCards => CanFinish && Ctx.Settings.DealsCards && !services.CardPick.Visible;

	private AthController Run
	{
		get
		{
			AthController run = services.SoloRun;

			return run?.Ctx.CurrentLevel == null || run.Ctx.IsOver || run.Ctx.Settings.Duel ? null : run;
		}
	}

	/// <summary>The multiplayer hunt this player hosts.</summary>
	private CommunityController Lobby
	{
		get
		{
			CommunityController hunt = services.CommunityRun.Hunt;

			return hunt?.Ctx.LevelUid == null || services.CommunityRun.Ctx?.IsOver != false ? null : hunt;
		}
	}

	public void AddFreeSkip(int skips)
	{
		if (Ctx.AvaiableFreeSkips + skips < 0)
		{
			return;
		}

		Touch($"{skips} free skips");
		Ctx.AvaiableFreeSkips += skips;
	}

	/// <summary>More lives, or fewer, but never the last one: that only a lost level takes.</summary>
	public void AddLife(int lives)
	{
		if (Ctx.LivesLeft + lives < 1)
		{
			return;
		}

		Touch($"{lives} lives");
		Ctx.Cards.AddLives(lives);
	}

	public void Broken()
	{
		Touch("a broken level");
		AthRequests.SkipBroken();
	}

	public async void DealCards(bool good)
	{
		Touch(good ? "good cards" : "bad cards");

		try
		{
			await new CardDealer(Run).DealAsync(good, good ? "GOOD CARDS" : "BAD CARDS");
		}
		catch (Exception e)
		{
			Logger.LogError($"HuntDebug: Could not deal cards: {e.Message}\n{e.StackTrace}");
		}
	}

	public void EndHunt()
	{
		Touch("the end of the hunt");

		if (Run != null)
		{
			Run.EndEarly();
			return;
		}

		Lobby?.Conclude();
	}

	/// <summary>Ends the attempt with this time. Only ATH hears of it: no finish for the game, the server or GTR.</summary>
	public void Finish(float time)
	{
		if (Run?.CurrentLeafState is not StateAthWaitingForFinish driving || time <= 0f)
		{
			return;
		}

		Touch($"a finish in {TimeFormatter.FormatTime(time)}");
		driving.Finish(time);
	}

	/// <summary>Sets the clock a moment before the mark. The hunt does the rest.</summary>
	public void GoTo(HuntMark mark)
	{
		if (!Has(mark))
		{
			return;
		}

		SetClock(TimeSpan.FromMilliseconds(MarkMs(mark) + _leadMs));
	}

	/// <summary>Whether the hunt being played ever gets to the mark.</summary>
	public bool Has(HuntMark mark)
	{
		if (!CanSetClock)
		{
			return false;
		}

		return mark switch
		{
			HuntMark.HalfTime => Ctx == null || Ctx.Settings.Timed,
			HuntMark.LowTime or HuntMark.FinalSkip => Ctx?.Settings.SkipsCost == true,
			_ => true,
		};
	}

	/// <summary>The attempt being driven is the last one the rules give.</summary>
	public void LastAttempt()
	{
		Touch("the last attempt");
		Ctx.CurrentLevel.Attempt = Ctx.LevelRules.AttemptLimit;
	}

	public void MoveClock(TimeSpan by)
	{
		SetClock(Clock + by);
	}

	public void NextLevel()
	{
		Touch("the next level");

		if (Run != null)
		{
			Run.SkipLevel();
			return;
		}

		Lobby?.SkipLevel();
	}

	/// <summary>
	///     A time that just takes the medal on this level, or 0 when it has none. Bronze stands for a finish without any medal
	///     the hunt knows.
	/// </summary>
	public float TimeFor(HuntMedal medal)
	{
		Level level = Ctx?.CurrentLevel;

		if (level == null)
		{
			return 0f;
		}

		return medal switch
		{
			HuntMedal.WorldRecord => (float)((level.Board?.WorldRecordTime ?? 0d) * _faster),
			HuntMedal.Author => (float)(level.AuthorTime * _faster),
			HuntMedal.Gold => (float)((level.AuthorTime + level.GoldTime) * 0.5d),
			_ => (float)(SlowestMedal(level) * _slower),
		};
	}

	/// <summary>The slowest time that still takes a medal of the hunt. A medal for any finish has none.</summary>
	private static double SlowestMedal(Level level)
	{
		double[] times = [level.GoldTime, level.SkipTime, level.TargetTime];

		return times.Where(time => time < TimeFormatter.NoLimit).Max();
	}

	private double MarkMs(HuntMark mark)
	{
		RunSettings rules = Ctx?.Settings ?? Lobby.Ctx.Settings;

		return mark switch
		{
			HuntMark.HalfTime => rules.DurationMs / 2d,
			HuntMark.LowTime => Ctx.PenaltyTimeInMilliseconds * 2d,
			HuntMark.FinalSkip => Ctx.PenaltyTimeInMilliseconds,
			HuntMark.LastMinute => 60000d,
			HuntMark.LastTenSeconds => 10000d,
			_ => 0d,
		};
	}

	private void SetClock(TimeSpan left)
	{
		if (!CanSetClock)
		{
			return;
		}

		TimeSpan set = left < TimeSpan.Zero ? TimeSpan.Zero : left;

		Touch($"the clock at {TimeFormatter.FormatDuration((int)set.TotalMilliseconds)}");

		if (Ctx != null)
		{
			Ctx.SetClock(set);
			return;
		}

		Lobby.Ctx.SetClock(set);
		services.CommunityRun.FollowSetClock(set);
	}

	private void Touch(string what)
	{
		AthCtx own = Ctx ?? services.CommunityRun.Ctx;

		if (own != null)
		{
			own.Cheated = true;
		}

		Logger.LogInfo($"HuntDebug: {what}.");
	}
}
