using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     Judges a finish, or the end of the hunt without one: the best medal the level has by now, which one is still missing, the times with the fastest on top, and
///     what the respawn key does next. The <see cref="FinishPanel" /> draws it in place of the game's own texts, which are
///     blank meanwhile.
/// </summary>
public class FinishVerdict
{
	private const string _completed = "Level completed";

	private const string _authorWord = "AUTHOR MEDAL";

	private const string _goldWord = "GOLD MEDAL";

	private const string _missWord = "NO MEDAL";

	private const string _keepGoing = "Keep going!";

	private const string _owned = "You already have it";

	private const string _getNow = "Now get the";

	private const string _skipUnlocked = "Consolation Skip unlocked";

	private const string _skipReady = "Consolation Skip ready";

	private const string _nextLevel = "to play the next level";

	private const string _tryAgain = "to try again";

	private const string _seeRecap = "to see your recap";

	/// <summary>Without Autoskip a respawn only respawns; Skip in the pause menu is what moves on.</summary>
	private const string _pauseThenSkip = "Pause, then Skip";

	/// <summary>The same without the hunt's buttons in the pause menu.</summary>
	private const string _runBarSkip = "Skip on the Hunt Bar";

	private const string _runOverWord = "HUNT OVER";

	/// <summary>What the prompt calls the key when the game cannot name it.</summary>
	private const string _unnamedKey = "Respawn";

	/// <summary>What the game's labels hold meanwhile. The game takes an empty result for no result.</summary>
	private const string _blank = " ";

	private readonly BorrowedLabel _headline = new();

	private readonly BorrowedLabel _prompt = new();

	private readonly BorrowedLabel _times = new();

	/// <summary>The finish on the screen, or null without one.</summary>
	public FinishView View { get; private set; }

	public void Draw(ReadyToReset player, AthCtx ctx)
	{
		PlayerScreenPointer screen = player.screenPointer;

		_headline.Take(screen.resultTime);
		_times.Take(screen.resultCheckpoints);
		_prompt.Take(screen.resultPressAnythingToContinue);
		_headline.Write(_blank);
		_times.Write(_blank);
		_prompt.Write(_blank);
		View = Judge(ctx, KeyName(player));
	}

	/// <summary>Gives every label back, and only puts the old text back where ATH's is still on it.</summary>
	public void Restore()
	{
		View = null;
		_headline.GiveBack();
		_times.GiveBack();
		_prompt.GiveBack();
	}

	private static FinishView Judge(AthCtx ctx, string key)
	{
		FinishView view = new() { Rows = Times(ctx), Note = Note(ctx) };

		Entitle(view, ctx);
		Prompt(view, ctx, key);

		return view;
	}

	/// <summary>The best medal the level has by now, new or not, and the one still missing. A hunt that is over says only that.</summary>
	private static void Entitle(FinishView view, AthCtx ctx)
	{
		HuntMedal goal = ctx.LevelRules.Goal;

		if (ctx.IsOver)
		{
			Say(view, _runOverWord, Color.Style.Status.Alert, null, Color.Style.Text.Default);
			return;
		}

		if (ctx.LastRunMedalStatus == LevelStatus.Target)
		{
			Award(view, goal, _completed, Color.Style.Status.Positive);
			return;
		}

		if (ctx.CurrentLevel.TargetBeaten)
		{
			Award(view, goal, _owned, Color.Style.Text.Default);
			return;
		}

		if (ctx.CurrentLevel.SecondAcquired)
		{
			Award(view, ctx.LevelRules.SkipMedal, $"{_getNow} {RunSettings.NameOf(goal)}", Color.Style.Text.Default);
			return;
		}

		view.Picture = UiMedal.OhNo;
		Say(view, _missWord, Color.Style.Status.Penalty, _keepGoing, Color.Style.Text.Default);
	}

	private static void Award(FinishView view, HuntMedal medal, string line, Color32 lineColor)
	{
		view.Picture = MedalArt.PictureOf(medal);
		Say(view, MedalWord(medal), MedalColours.Of(medal), line, lineColor);
	}

	private static void Say(FinishView view, string title, Color32 titleColor, string line,
		Color32 lineColor)
	{
		view.Title = title;
		view.TitleColor = titleColor;
		view.Line = line;
		view.LineColor = lineColor;
	}

	/// <summary>The medal as the title shouts it: "AUTHOR MEDAL", "GOLD MEDAL", "APEX", "WORLD RECORD".</summary>
	private static string MedalWord(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.Author => _authorWord,
			HuntMedal.Gold => _goldWord,
			_ => RunSettings.NameOf(medal).ToUpperInvariant()
		};
	}

	/// <summary>Your time among the target and the medal under it, the fastest on top. None when the hunt ended without a finish.</summary>
	private static List<FinishRow> Times(AthCtx ctx)
	{
		double yours = ctx.LastRunTime;

		if (yours < 0d)
		{
			return [];
		}

		List<FinishRow> rows = [new(null, yours, 0d)];

		AddMedal(rows, ctx.LevelRules.Goal, ctx.CurrentLevel.TargetTime, yours);

		if (ctx.LevelRules.HasSkipMedal)
		{
			AddMedal(rows, ctx.LevelRules.SkipMedal, ctx.CurrentLevel.SkipTime, yours);
		}

		return rows.OrderBy(row => row.Time).ToList();
	}

	/// <summary>Nothing for a medal without a time, like the record nobody has set yet.</summary>
	private static void AddMedal(List<FinishRow> rows, HuntMedal medal, double time, double yours)
	{
		if (time <= 0d || time >= TimeFormatter.NoLimit)
		{
			return;
		}

		rows.Add(new FinishRow(medal, time, yours - time));
	}

	/// <summary>What the medal under the target is good for while the target is missing.</summary>
	private static string Note(AthCtx ctx)
	{
		if (ctx.IsOver || ctx.Overtime || ctx.CurrentLevel.Status != LevelStatus.Second)
		{
			return null;
		}

		return ctx.LastRunMedalStatus == LevelStatus.Second && ctx.LastRunMedalWasNew ? _skipUnlocked : _skipReady;
	}

	/// <summary>
	///     What the respawn key does now: the recap once overtime is spent, the next level once the author time is
	///     taken, another go otherwise. After an author time without Autoskip a press only respawns, so the
	///     prompt points to Skip in the pause menu or on the Hunt Bar - except in overtime, where a respawn ends the run.
	/// </summary>
	private static void Prompt(FinishView view, AthCtx ctx, string key)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		bool respawns = ctx.LastRunMedalStatus != LevelStatus.Target || ctx.IsOver || ctx.Overtime || ctx.LobbyMovesOn
		                || ctx.Settings.AutoskipFor(config.Autoskip.Value) != AutoskipMode.Disabled;

		if (respawns)
		{
			view.Key = key;
			view.Next = Action(ctx);
			return;
		}

		view.Next = $"{(config.PauseMenuHuntButtons.Value ? _pauseThenSkip : _runBarSkip)} {Action(ctx)}";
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
}
