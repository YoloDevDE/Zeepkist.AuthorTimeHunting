using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using TMPro;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     Judges a finish: your best medal on the level, whether this attempt unlocked it, and
///     the time driven among the medals it was about. The <see cref="FinishPanel" /> draws it in place of the game's own time and
///     checkpoints, which are blank meanwhile. The game's prompt says what the respawn key does next.
/// </summary>
public class FinishVerdict
{
	private const string _authorWord = "AUTHOR";

	private const string _missWord = "NO MEDAL";

	private const string _unlocked = "UNLOCKED";

	private const string _unchanged = "UNCHANGED";

	private const string _forRecap = "Respawn for your recap";

	private const string _levelFailed = "Level failed!";

	private const string _targetMissed = "Target missed!";

	private const string _doesNotCount = "This finish does not count.";

	private const string _skipIsFree = "You can skip for free now.";

	private const string _targetReached = "Target reached!";

	private const string _grindOrSkip = "Target reached! Grind it or skip to the next level.";

	private const string _nextLevel = "to play the next level!";

	private const string _tryAgain = "to try again!";

	private const string _seeRecap = "to see your recap!";

	/// <summary>Without Autoskip a respawn only respawns; Skip in the pause menu is what moves on.</summary>
	private const string _pauseThenSkip = "Pause, then Skip";

	/// <summary>The same without the hunt's buttons in the pause menu.</summary>
	private const string _huntBarSkip = "Skip on the Hunt Bar";

	/// <summary>What the prompt calls the key when the game cannot name it.</summary>
	private const string _unnamedKey = "Respawn";

	/// <summary>What the game's labels hold meanwhile. The game takes an empty result for no result.</summary>
	private const string _blank = " ";

	/// <summary>How many frames the game's texts stay hidden while the finish is not judged yet. One that never is gets them back.</summary>
	private const int _framesToJudge = 10;

	private readonly BorrowedLabel _headline = new();

	private readonly BorrowedLabel _prompt = new();

	private readonly BorrowedLabel _times = new();

	/// <summary>The frame the game's texts were hidden in.</summary>
	private int _hiddenAt = -_framesToJudge;

	/// <summary>The finish on the screen, or null without one.</summary>
	public FinishView View { get; private set; }

	/// <summary>Takes the finish off the screen without bringing the game's texts back.</summary>
	public void Dismiss()
	{
		View = null;
	}

	public void Draw(ReadyToReset player, AthCtx ctx)
	{
		if (View == null)
		{
			Logger.LogDebug($"FinishVerdict: Judged {Time.frameCount - _hiddenAt} frames after the game's texts were hidden.");
		}

		Blank(player.screenPointer);
		WritePrompt(player, ctx);
		View = Judge(ctx, ctx.Settings.AutoskipFor(Plugin.Instance.MyConfig.Autoskip.Value));
	}

	/// <summary>No finish to show. Texts just hidden stay so for a moment, as their finish may still be judged.</summary>
	public void Rest()
	{
		if (Time.frameCount - _hiddenAt < _framesToJudge)
		{
			return;
		}

		Restore();
	}

	/// <summary>Gives every label back, and only puts the old text back where ATH's is still on it.</summary>
	public void Restore()
	{
		View = null;
		_headline.GiveBack();
		_prompt.GiveBack();
		_times.GiveBack();
	}

	/// <summary>Takes the game's place for a finish about to be judged. One that never is gets the game's time after all.</summary>
	public void Take(PlayerScreenPointer screen, float time)
	{
		_hiddenAt = Time.frameCount;
		Blank(screen);
		_headline.Hold(TimeFormatter.FormatTime(time));
	}

	/// <summary>In a Community Medal Hunt the lobby moves on, so a respawn is always another go - until the hunt is over.</summary>
	private static string Action(AthCtx ctx)
	{
		if (ctx.LobbyMovesOn && !ctx.IsOver)
		{
			return _tryAgain;
		}

		if (ctx.Overtime || ctx.IsOver)
		{
			return _seeRecap;
		}

		return ctx.LastRunMedalStatus == LevelStatus.Target || ctx.OnLastAttempt ? _nextLevel : _tryAgain;
	}

	/// <summary>Nothing for a medal without a time, like the record nobody has set yet.</summary>
	private static void AddMedal(List<FinishRow> rows, HuntMedal medal, double time, double yours, bool reached)
	{
		if (time <= 0d || time >= TimeFormatter.NoLimit)
		{
			return;
		}

		rows.Add(new FinishRow(FinishRowKind.Medal, time, yours - time) { Medal = medal, Reached = reached });
	}

	/// <summary>The target or the medal under it, whichever your own runs took, or null. What a teammate took does not count.</summary>
	private static HuntMedal? BestMedal(AthCtx ctx)
	{
		Level level = ctx.CurrentLevel;

		if (level.BestReaches(level.TargetTime))
		{
			return ctx.LevelRules.Goal;
		}

		return ctx.LevelRules.HasSkipMedal && level.BestReaches(level.SkipTime) ? ctx.LevelRules.SkipMedal : null;
	}

	/// <summary>What the attempt brought, beside your best medal on the level.</summary>
	private static void Entitle(FinishView view, AthCtx ctx)
	{
		HuntMedal? best = BestMedal(ctx);

		if (best == null)
		{
			view.Picture = UiMedal.OhNo;
			Say(view, _missWord, Color.HudStyle.Status.Bad);
			return;
		}

		view.Picture = MedalArt.PictureOf(best.Value);

		if (ctx.LastRunMedalWasNew)
		{
			Say(view, $"{MedalWord(best.Value)} {_unlocked}", MedalColours.OverRace(best.Value));
			return;
		}

		Say(view, _unchanged, Color.HudStyle.Text.Strong);
	}

	/// <summary>Whether this attempt could still unlock the medal under the target, or just did.</summary>
	private static bool HuntsSkipMedal(AthCtx ctx)
	{
		return BestMedal(ctx) == null || (ctx.LastRunMedalStatus == LevelStatus.Second && ctx.LastRunMedalWasNew);
	}

	private static FinishView Judge(AthCtx ctx, AutoskipMode autoskip)
	{
		FinishView view = new() { Attempt = ctx.CurrentLevel.Attempt, AttemptLimit = ctx.LevelRules.AttemptLimit };

		if (ctx.InvalidRunTime >= 0d)
		{
			Reject(view, ctx);
			return view;
		}

		Entitle(view, ctx);
		view.Rows = Times(ctx);
		view.Line = LineOf(ctx, autoskip);

		return view;
	}

	/// <summary>The key the player has bound to respawn, named the way the game's own prompt names it.</summary>
	private static string KeyName(ReadyToReset player)
	{
		New_ControlCar car = player.GetComponent<New_ControlCar>();

		if (car == null || car.ResetAction == null)
		{
			return _unnamedKey;
		}

		string name = car.ResetAction.GetLocalizedName();

		return string.IsNullOrEmpty(name) ? _unnamedKey : name;
	}

	/// <summary>What the finish lets you do now, or null when it changed nothing. A hunt that is over says when its recap comes.</summary>
	private static string LineOf(AthCtx ctx, AutoskipMode autoskip)
	{
		if (ctx.IsOver)
		{
			return RecapLine(ctx);
		}

		bool stays = !ctx.Overtime && !ctx.HasReachedEnd;

		if (ctx.LastRunMedalStatus == LevelStatus.Target)
		{
			return stays && !ctx.LobbyMovesOn && autoskip != AutoskipMode.OnSuccess ? _grindOrSkip : _targetReached;
		}

		bool skipsHadPrice = ctx.Settings.SkipsCost || ctx.Settings.LifeCount > 0;
		bool unlocked = ctx.LastRunMedalStatus == LevelStatus.Second && ctx.LastRunMedalWasNew;

		if (stays && skipsHadPrice && unlocked)
		{
			return _skipIsFree;
		}

		return LosesLevel(ctx) ? LossOf(ctx) : null;
	}

	/// <summary>Whether the level's last attempt was driven and the hunt goes on after it.</summary>
	private static bool LosesLevel(AthCtx ctx)
	{
		return !ctx.Overtime && !ctx.HasReachedEnd && !ctx.LobbyMovesOn && ctx.OnLastAttempt;
	}

	/// <summary>The level's last attempt is through without the target. With the consolation medal the level is not failed.</summary>
	private static string LossOf(AthCtx ctx)
	{
		return BestMedal(ctx) == null ? _levelFailed : _targetMissed;
	}

	/// <summary>The medal as the title shouts it: "AUTHOR", "GOLD", "APEX", "WORLD RECORD".</summary>
	private static string MedalWord(HuntMedal medal)
	{
		return medal == HuntMedal.Author ? _authorWord : RunSettings.NameOf(medal).ToUpperInvariant();
	}

	/// <summary>With the same time as you, a medal you reached stands under you and one you missed over you.</summary>
	private static int PlaceInTie(FinishRow row)
	{
		if (row.Kind == FinishRowKind.Yours)
		{
			return 1;
		}

		return row.Reached ? 2 : 0;
	}

	/// <summary>
	///     After the target without Autoskip a press only respawns, so the prompt points to Skip - except in overtime, where a
	///     respawn ends the hunt.
	/// </summary>
	private static string Prompt(AthCtx ctx, string key)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		bool respawns = ctx.LastRunMedalStatus != LevelStatus.Target || ctx.IsOver || ctx.Overtime || ctx.LobbyMovesOn ||
		                ctx.Settings.AutoskipFor(config.Autoskip.Value) != AutoskipMode.Disabled;

		if (respawns)
		{
			return $"Press <color={Color.ToHex(Color.HudStyle.Text.Key)}>{key}</color> {Action(ctx)}";
		}

		return $"{(config.PauseMenuHuntButtons.Value ? _pauseThenSkip : _huntBarSkip)} {Action(ctx)}";
	}

	private static string RecapLine(AthCtx ctx)
	{
		return ctx.RecapIn == null ? _forRecap : $"Hunt over! Recap in {ctx.RecapIn}";
	}

	/// <summary>A finish with checkpoints missed: how many, and your time, which counts for nothing.</summary>
	private static void Reject(FinishView view, AthCtx ctx)
	{
		string checkpoints = ctx.MissedCheckpoints == 1 ? "CHECKPOINT" : "CHECKPOINTS";

		view.Picture = UiMedal.OhNo;
		Say(view, $"{ctx.MissedCheckpoints} {checkpoints} MISSED", Color.HudStyle.Status.Bad);
		view.Rows = [new FinishRow(FinishRowKind.Yours, ctx.InvalidRunTime, 0d)];
		view.Line = RejectedLineOf(ctx);
	}

	private static string RejectedLineOf(AthCtx ctx)
	{
		if (ctx.IsOver)
		{
			return RecapLine(ctx);
		}

		return LosesLevel(ctx) ? LossOf(ctx) : _doesNotCount;
	}

	private static void Say(FinishView view, string title, Color32 color)
	{
		view.Title = title;
		view.TitleColor = color;
	}

	/// <summary>
	///     The target, the medal under it until that is unlocked, your best time before this one, and yours, the fastest first
	///     like on a leaderboard.
	/// </summary>
	private static List<FinishRow> Times(AthCtx ctx)
	{
		double yours = ctx.LastRunTime;

		List<FinishRow> rows = [];

		AddMedal(rows, ctx.LevelRules.Goal, ctx.CurrentLevel.TargetTime, yours, ctx.LastRunMedalStatus == LevelStatus.Target);

		if (ctx.LevelRules.HasSkipMedal && HuntsSkipMedal(ctx))
		{
			AddMedal(
				rows,
				ctx.LevelRules.SkipMedal,
				ctx.CurrentLevel.SkipTime,
				yours,
				ctx.LastRunMedalStatus == LevelStatus.Second
			);
		}

		if (ctx.BestBefore > 0d)
		{
			rows.Add(new FinishRow(FinishRowKind.Best, ctx.BestBefore, yours - ctx.BestBefore));
		}

		rows.Add(new FinishRow(FinishRowKind.Yours, yours, 0d));

		return rows.OrderBy(row => row.Time).ThenBy(PlaceInTie).ToList();
	}

	private void Blank(PlayerScreenPointer screen)
	{
		_headline.Take(screen.resultTime);
		_times.Take(screen.resultCheckpoints);
		_headline.Write(_blank);
		_times.Write(_blank);
	}

	/// <summary>The game's own prompt, once it is up, with what comes next and the key in color.</summary>
	private void WritePrompt(ReadyToReset player, AthCtx ctx)
	{
		TMP_Text label = player.screenPointer.resultPressAnythingToContinue;

		if (string.IsNullOrEmpty(label.text))
		{
			return;
		}

		_prompt.Take(label);
		_prompt.Write(Prompt(ctx, KeyName(player)));
	}
}
