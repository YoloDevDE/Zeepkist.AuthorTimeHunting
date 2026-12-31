using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using TMPro;
using UnityEngine;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     The game's own finish panel, answering the question this mode actually asks. The headline says the level is
///     done and what it was worth, the checkpoint count gives way to the times, and the prompt under it says what
///     the respawn key does next.
/// </summary>
public class FinishVerdict
{
	private const string _completed = "Level Completed";

	private const string _authorWord = "AUTHOR MEDAL";

	private const string _goldWord = "GOLD MEDAL";

	private const string _missWord = "NO MEDAL";

	private const string _keepGoing = " Keep going!";

	private const string _acquired = " acquired!";

	private const string _goldNote = "You can now use the Consolation Skip!";

	private const string _nextLevel = "to play the next level!";

	private const string _tryAgain = "to try again!";

	private const string _seeRecap = "to see your recap!";

	private const string _press = "Press";

	/// <summary>Without Autoskip a respawn only respawns; Skip in the pause menu is what moves on.</summary>
	private const string _pauseThenSkip = "Pause, then Skip,";

	/// <summary>The same without the hunt's buttons in the pause menu.</summary>
	private const string _runBarSkip = "Skip on the Hunt Bar";

	private const string _runOverWord = "HUNT OVER";

	/// <summary>What the prompt calls the key when the game cannot name it.</summary>
	private const string _unnamedKey = "respawn";

	/// <summary>The checkpoint count is drawn huge. The times only need a fraction of that.</summary>
	private const string _timesSize = "38%";

	/// <summary>Every character of the times as wide as every other, so their columns line up when centered.</summary>
	private const string _monoSpace = "0.6em";

	/// <summary>The widest label, "Gold", plus the gap to its value.</summary>
	private const int _labelWidth = 6;

	/// <summary>The widest value, a time like "00:40.024" or a gap like "+1:02.345", plus the space before it.</summary>
	private const int _valueWidth = 10;

	/// <summary>
	///     Between "Level Completed" and the medal under it: an empty line at a fraction of the size, so the two
	///     lines do not touch.
	/// </summary>
	private const string _lineGap = "<br><size=30%> </size><br>";

	/// <summary>
	///     An invisible value as wide as the gap, so the row without one is as wide as the row with one and both
	///     center on the same column. TMP leaves trailing spaces out when it centers.
	/// </summary>
	private static readonly string _blankValue = "<alpha=#00>" + new string('0', _valueWidth) + "<alpha=#FF>";

	private static readonly string _white = Color.ToHex(Color.HudStyle.Surface.White);

	private static readonly string _gap = Color.ToHex(Color.HudZeepkist.Medal.Gold);

	private static readonly string _authorColor = Color.ToHex(Color.HudZeepkist.Medal.AuthorText);

	private static readonly string _missColor = Color.ToHex(Color.HudStyle.Status.Penalty);

	private static readonly string _aheadColor = Color.ToHex(Color.HudStyle.Status.Positive);

	private static readonly string _labelColor = Color.ToHex(Color.HudStyle.Text.Default);

	private static readonly string _yoursColor = Color.ToHex(Color.HudStyle.Text.Yours);

	private static readonly string _keyColor = Color.ToHex(Color.HudStyle.Text.Key);

	private static readonly string _overColor = Color.ToHex(Color.HudStyle.Status.Alert);

	private readonly BorrowedLabel _headline = new();

	private readonly BorrowedLabel _prompt = new();

	private readonly BorrowedLabel _times = new();

	public void Draw(ReadyToReset player, AthCtx ctx, MedalSpriteAsset medals)
	{
		PlayerScreenPointer screen = player.screenPointer;

		if (screen.resultTime == null)
		{
			return;
		}

		_headline.Take(screen.resultTime);
		_times.Take(screen.resultCheckpoints);
		_times.UseFont(GameFonts.Mono);

		MedalSpriteAsset sprites = medals.Install(screen.resultTime) ? medals : null;

		_headline.Write(Headline(ctx, sprites));
		_times.Write(Times(ctx));
		DrawPrompt(player, ctx);
	}

	/// <summary>Gives every label back, and only puts the old text back where the verdict is still on it.</summary>
	public void Restore()
	{
		_headline.GiveBack();
		_times.GiveBack();
		_prompt.GiveBack();
	}

	/// <summary>
	///     Waits for the game to put its own prompt up, so the rewrite appears when the game's would have, blinking
	///     the way the game's does.
	/// </summary>
	private void DrawPrompt(ReadyToReset player, AthCtx ctx)
	{
		TMP_Text label = player.screenPointer.resultPressAnythingToContinue;

		if (label == null || string.IsNullOrEmpty(label.text))
		{
			return;
		}

		_prompt.Take(label);
		_prompt.Write(Prompt(ctx, KeyName(player)));
	}

	/// <summary>
	///     What the run was worth. Only the author medal completes a level, so only it gets the green line on top,
	///     two lines down so it clears the Hunt Bar. A finish that ended the run says only that.
	/// </summary>
	private static string Headline(AthCtx ctx, MedalSpriteAsset medals)
	{
		if (ctx.IsOver)
		{
			return $"<br><br><color={_overColor}>{_runOverWord}</color>";
		}

		switch (ctx.LastRunMedalStatus)
		{
			case LevelStatus.Target:
				return $"<br><br><color={_aheadColor}>{_completed}</color>{Tick(medals)}{_lineGap}"
				       + Medal(medals, MedalSpriteAsset.Of(ctx.LevelRules.Goal), MedalWord(ctx.LevelRules.Goal), _authorColor,
					       _acquired);

			case LevelStatus.Second when ctx.LastRunMedalWasNew:
				return Medal(medals, MedalSpriteAsset.Of(ctx.LevelRules.SkipMedal), MedalWord(ctx.LevelRules.SkipMedal), _gap,
					_acquired);

			default:
				return Medal(medals, MedalSpriteAsset.OhNo, _missWord, _missColor, _keepGoing);
		}
	}

	/// <summary>The medal as the headline shouts it: "AUTHOR MEDAL", "GOLD MEDAL", "APEX", "WORLD RECORD".</summary>
	private static string MedalWord(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.Author => _authorWord,
			HuntMedal.Gold => _goldWord,
			_ => RunSettings.NameOf(medal).ToUpperInvariant()
		};
	}

	/// <summary>A green tick behind "Level Completed". The headline reads fine without it.</summary>
	private static string Tick(MedalSpriteAsset medals)
	{
		if (medals == null || !medals.Has(MedalSpriteAsset.Check))
		{
			return "";
		}

		return " " + MedalSpriteAsset.Tag(MedalSpriteAsset.Check, _aheadColor);
	}

	/// <summary>
	///     The medal in front of its name, only the name in the medal's color and the rest in white, in a smaller
	///     type than the game's. The medal is sized with the words, so it sits centered on their line.
	/// </summary>
	private static string Medal(MedalSpriteAsset medals, int medal, string word, string color, string rest)
	{
		string named = $"<color={color}>{word}</color><color={_white}>{rest}</color>";

		if (medals == null || !medals.Has(medal))
		{
			return $"<size=70%>{named}</size>";
		}

		return $"<size=70%>{MedalSpriteAsset.Tag(medal, _white)} {named}</size>";
	}

	/// <summary>Your time with the gap to the hunt's target beside it, and the target under it.</summary>
	private static string Times(AthCtx ctx)
	{
		double yours = ctx.LastRunTime;
		double target = ctx.CurrentLevel?.TargetTime ?? 0d;
		string label = ctx.LevelRules.GoalLabel;

		if (target <= 0d)
		{
			return Sized(Mono(Yours(yours) + _blankValue));
		}

		if (ctx.LastRunMedalStatus == LevelStatus.Second && ctx.LastRunMedalWasNew)
		{
			return Sized(GoldTimes(ctx, yours, target, label));
		}

		return Sized(Mono($"{Yours(yours)}{Gap(yours - target)}<br>{Labelled(label, target)}{_blankValue}"));
	}

	/// <summary>
	///     A new gold sits between the two: the target on top with how far off it is, your time in the middle, the
	///     gold time under it with how far under it you came, and what the gold changes.
	/// </summary>
	private static string GoldTimes(AthCtx ctx, double yours, double target, string label)
	{
		double gold = ctx.CurrentLevel?.SkipTime ?? 0d;
		string targetRow = Labelled(label, target) + Gap(yours - target);
		string goldRow = Labelled(ctx.Settings.SkipLabel, gold) + Gap(yours - gold);

		return Mono($"{targetRow}<br>{Yours(yours)}{_blankValue}<br>{goldRow}")
		       + $"<br><color={_aheadColor}>{_goldNote}</color>";
	}

	private static string Yours(double time)
	{
		return Row("You", TimeFormatter.FormatTime(time), _yoursColor, _yoursColor);
	}

	private static string Labelled(string label, double time)
	{
		return Row(label, TimeFormatter.FormatTime(time), _labelColor, _white);
	}

	/// <summary>One row: the label padded on the right, the value on the left, both at a fixed width.</summary>
	private static string Row(string label, string value, string labelColor, string valueColor)
	{
		return $"<color={labelColor}>{label.PadRight(_labelWidth)}</color>"
		       + $"<color={valueColor}>{value.PadLeft(_valueWidth)}</color>";
	}

	/// <summary>How far your time is from a medal's: green under it, gold over it.</summary>
	private static string Gap(double delta)
	{
		string color = delta <= 0d ? _aheadColor : _gap;

		return $"<color={color}>{TimeFormatter.FormatDelta(delta).PadLeft(_valueWidth)}</color>";
	}

	private static string Mono(string rows)
	{
		return $"<mspace={_monoSpace}>{rows}</mspace>";
	}

	private static string Sized(string text)
	{
		return $"<size={_timesSize}>{text}</size>";
	}

	/// <summary>
	///     What the respawn key does now: the recap once overtime is spent, the next level once the author time is
	///     taken, another go otherwise. After an author time without Autoskip a press only respawns, so the
	///     prompt points to Skip in the pause menu or on the Hunt Bar - except in overtime, where a respawn ends the run.
	/// </summary>
	private static string Prompt(AthCtx ctx, string key)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		if (ctx.LastRunMedalStatus != LevelStatus.Target || ctx.IsOver || ctx.Overtime || ctx.LobbyMovesOn ||
		    ctx.Settings.AutoskipFor(config.Autoskip.Value) != AutoskipMode.Disabled)
		{
			return $"<color={_white}>{_press} </color><color={_keyColor}>{key}</color><color={_white}> {Action(ctx)}</color>";
		}

		string skip = config.PauseMenuHuntButtons.Value ? _pauseThenSkip : _runBarSkip;

		return $"<color={_white}>{skip} {Action(ctx)}</color>";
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
