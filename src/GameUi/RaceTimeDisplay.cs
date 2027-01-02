using System;
using System.Collections.Generic;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.States;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using TMPro;
using UnityEngine;
using ZeepSDK.Racing;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     Rewrites the game's own running-time display into the only number that decides anything: how much time is
///     left before the next medal is gone.
/// </summary>
public class RaceTimeDisplay : IDisposable
{
	private const string _monoSpace = "0.62em";

	private const int _labelWidth = 3;

	/// <summary>Glyphs in "00:00.000".</summary>
	private const int _timeWidth = 9;

	private const string _minusSign = "-";

	/// <summary>What the medal row says while any finish takes the medal.</summary>
	private const string _anyTimeWords = "ANY TIME";

	/// <summary>Drawn but not seen: the row keeps its place, the player keeps their eye still.</summary>
	private const string _hiddenHex = "#00000000";

	/// <summary>What GameMaster sets its physics clock to when a level restarts.</summary>
	private const float _countdownSeconds = 1.749f;

	/// <summary>
	///     Halfway, which is the whole point: red at the start of the countdown, amber here, green on the release
	///     puts the same gap between each pair.
	/// </summary>
	private const float _amberAt = _countdownSeconds / 2f;

	private const float _greenHoldSeconds = 1f;

	/// <summary>How long the attempt and the lights stay after the release, and how long they then take to fade.</summary>
	private const float _staySeconds = 0.5f;

	private const float _fadeSeconds = 0.5f;

	/// <summary>The two rows at the game's own size crowd the screen, so the label is drawn smaller.</summary>
	private const float _fontScale = 0.7f;

	private const double _shortestLevelWorthLights = 2d;

	private const int _noLights = 0;

	/// <summary>The three the light actually has, each also how many lamps it lights.</summary>
	private const int _allRed = 1;

	private const int _allAmber = 2;

	private const int _greenStage = 3;

	private const double _closeFraction = 0.75;
	private const double _criticalFraction = 0.92;

	/// <summary>How the chase is going, in the three steps the color already had.</summary>
	private const int _paceSafe = 0;

	private const int _paceClose = 1;

	private const int _paceCritical = 2;

	/// <summary>How often the warning swings from yellow to red and back.</summary>
	private const float _pulsesPerSecond = 1.2f;

	private static readonly string _plainHex = Hex(Color.HudStyle.Surface.White);

	/// <summary>How the medal being chased is going: comfortable, then tight.</summary>
	private static readonly string _safeHex = Hex(Color.HudStyle.Status.Positive);

	private static readonly string _closeHex = Hex(Color.HudStyle.Status.Close);

	private static readonly string _amberHex = Hex(Color.HudStyle.Status.Close);

	/// <summary>The medal is in the bag: nothing left to run out of.</summary>
	/// <summary>Nothing left to chase. Full red, the one color that cannot be read as anything else.</summary>
	private static readonly string _missedHex = Hex(Color.HudStyle.Status.Alert);

	/// <summary>The place a sign takes up on a time that has none.</summary>
	private static readonly string _noSign = Paint(_minusSign, _hiddenHex);

	/// <summary>A label cell with nothing in it, for the row that is only a clock.</summary>
	private static readonly string _emptyCell = new(' ', _labelWidth);

	/// <summary>What follows a medal, the sprite itself taking the first of the cell's three places.</summary>
	private static readonly string _besideSprite = new(' ', _labelWidth - 1);

	private readonly StartBanner _banner = new();

	private readonly RaceTimeBehaviour _behaviour;

	private readonly Dictionary<TMP_Text, LabelState> _borrowed = new();

	private readonly MedalSpriteAsset _medals;

	private readonly HudSounds _sounds;

	private readonly FinishVerdict _verdict = new();

	/// <summary>The attempt being started, taken during the countdown so the number holds while it fades.</summary>
	private int _attempt;

	/// <summary>
	///     The finish that last played its medal, as the level and its attempt. A respawn after the author time
	///     counts down again on the same finish, so a flag reset by the countdown would play it every frame.
	/// </summary>
	private int _celebratedAttempt;

	private Level _celebratedLevel;

	/// <summary>Whether the game's race results took the finish's place. They end with a respawn.</summary>
	private bool _dismissed;

	/// <summary>Whether this level already had gold when this attempt started.</summary>
	private bool _goldOwned;

	/// <summary>
	///     The level was respawned on after its author time: it is driven on with the attempts stopped, so the finish
	///     that took the author time is no longer on screen.
	/// </summary>
	private bool _grinding;

	/// <summary>The game's label the Stopwatch is drawn in, while it is.</summary>
	private TMP_Text _label;

	/// <summary>How the chase last sounded, so each step is played once as it is entered.</summary>
	private int _lastPace = _paceSafe;

	private int _lastStage = _noLights;

	/// <summary>Whether this attempt has already been told the author time is behind it.</summary>
	private bool _missedAuthor;

	/// <summary>Whether the player respawned since the last finish, which takes it off the screen.</summary>
	private bool _spawned;

	/// <summary>Whether the label took the medal sprites. If it did not, the two letters stand in.</summary>
	private bool _sprites;

	/// <summary>Whether this start was already announced as the level's last attempt.</summary>
	private bool _warnedOfLast;

	public RaceTimeDisplay(HudSounds sounds, AthImage worldRecord)
	{
		_sounds = sounds;
		_medals = new MedalSpriteAsset(worldRecord);

		GameObject host = new(nameof(RaceTimeDisplay)) { hideFlags = HideFlags.HideAndDontSave };

		Object.DontDestroyOnLoad(host);
		_behaviour = host.AddComponent<RaceTimeBehaviour>();
		_behaviour.Bind(this);
		RacingApi.PlayerSpawned += OnPlayerSpawned;
	}

	/// <summary>The medal pictures and the check, for any text of the game that should show them.</summary>
	public MedalSpriteAsset Medals => _medals;

	/// <summary>The finish on the screen, or null without one.</summary>
	public FinishView Finish => _verdict.View;

	/// <summary>The game's label the Stopwatch is drawn in, or null while it is not shown.</summary>
	public TMP_Text Label => _label;

	/// <summary>The attempt over the start lights, or null before the first one.</summary>
	public TMP_Text StartLabel => _banner.Label;

	public IHuntRun ActiveRun
	{
		get;
		set
		{
			field = value;

			if (value == null)
			{
				Restore();
			}
		}
	}

	/// <summary>A hunt is on a level.</summary>
	private bool IsActive => ActiveRun?.Ctx.CurrentLevel != null;

	private string AuthorCell =>
		Cell(MedalSpriteAsset.Of(Settings.Goal), Settings.GoalLabel, Hex(MedalColours.OverRace(Settings.Goal)), _plainHex);

	/// <summary>
	///     Whether a start on the level is an attempt at its target. Not once the player has taken it, between levels
	///     or after the run. One another player took can still be sniped.
	/// </summary>
	private bool HuntsTarget => ActiveRun.IsDriving && !ActiveRun.Ctx.IsOver && !ActiveRun.Ctx.CurrentLevel.TargetBeaten;

	/// <summary>The rules on the level, which name the medal it is hunted for and the one below it.</summary>
	private RunSettings Settings => ActiveRun.Ctx.LevelRules;

	private string GoldCell =>
		Cell(
			MedalSpriteAsset.Of(Settings.SkipMedal),
			Settings.SkipLabel,
			Hex(MedalColours.OverRace(Settings.SkipMedal)),
			_plainHex
		);

	/// <summary>The attempt is over and its time is on the board, until the next respawn. The level's clock may run on.</summary>
	private bool Finished
	{
		get
		{
			AthCtx ctx = ActiveRun?.Ctx;

			return ctx?.CurrentLevel != null && ctx.HasFinish && !_spawned && !_grinding;
		}
	}

	/// <summary>The game's race results opened: the finish goes for good, and the game's own texts stay hidden.</summary>
	public void DismissFinish()
	{
		_dismissed = true;
		_verdict.Dismiss();
	}

	public void Dispose()
	{
		RacingApi.PlayerSpawned -= OnPlayerSpawned;
		Restore();
		_medals.Dispose();
		_banner.Dispose();

		if (_behaviour != null)
		{
			Object.Destroy(_behaviour.gameObject);
		}
	}

	public void LateUpdate()
	{
		if (!IsActive || UiSwitch.Hidden)
		{
			Restore();
			return;
		}

		try
		{
			Draw();
		}
		catch (Exception e)
		{
			Logger.LogError($"RaceTimeDisplay: Failed, switching it off: {e.Message}\n{e.StackTrace}");
			ActiveRun = null;
		}
	}

	/// <summary>
	///     Whether ATH shows the finish just driven. Then the game must not write its own, as that flashes up before ATH's is
	///     there.
	/// </summary>
	public bool TakesResult(ReadyToReset player, float time)
	{
		if (!IsActive || (ActiveRun.Ctx.IsOver && !Finished) || _grinding || UiSwitch.Hidden ||
		    !Plugin.Instance.MyConfig.ShowStopwatch.Value || !Plugin.Instance.MyConfig.ShowFinishPanel.Value)
		{
			return false;
		}

		_verdict.Take(player.screenPointer, time);
		player.DisableRaceGUI();

		return true;
	}

	/// <summary>
	///     The clock itself goes red the moment the last medal is out of reach and stays that way, driving or finished.
	/// </summary>
	private static string ClockRow(bool countingDown, double clock, bool gone)
	{
		if (countingDown)
		{
			return Row(_emptyCell, Paint(_minusSign, _amberHex), TimeFormatter.FormatTime(clock), _amberHex);
		}

		return Row(_emptyCell, _noSign, TimeFormatter.FormatTime(clock), gone ? _missedHex : _plainHex);
	}

	private static int Countdown(float countedDown)
	{
		return countedDown < _amberAt ? _allRed : _allAmber;
	}

	/// <summary>
	///     How big the game's clock is with a time on it. It sizes itself, but only when drawn with a text while it is active:
	///     before that, as at the start of a level, it still has a far smaller size.
	/// </summary>
	private static float FullSize(TMP_Text label)
	{
		if (!label.enableAutoSizing)
		{
			return label.fontSize;
		}

		string text = label.text;

		label.text = TimeFormatter.FormatTime(0d);
		label.ForceMeshUpdate(true);

		float size = label.fontSize;

		label.text = text;

		return size;
	}

	private static string Hex(Color32 colour)
	{
		return Color.ToHex(colour);
	}

	private static string Mono(string text)
	{
		return $"<mspace={_monoSpace}>{text}</mspace>";
	}

	private static int Pace(double fraction)
	{
		if (fraction < _closeFraction)
		{
			return _paceSafe;
		}

		return fraction < _criticalFraction ? _paceClose : _paceCritical;
	}

	private static string Paint(string text, string hex)
	{
		return $"<color={hex}>{text}</color>";
	}

	/// <summary>A sine between 0 and 1.</summary>
	private static float Pulse()
	{
		return (Mathf.Sin(Time.unscaledTime * _pulsesPerSecond * 2f * Mathf.PI) + 1f) * 0.5f;
	}

	private static string Row(string cell, string sign, string time, string timeHex)
	{
		return cell + sign + Paint(time, timeHex);
	}

	private static int Stage(float physicsTime, double authorTime)
	{
		if (!Plugin.Instance.MyConfig.StartLights.Value)
		{
			return _noLights;
		}

		if (physicsTime < 0f)
		{
			return Countdown(_countdownSeconds + physicsTime);
		}

		if (physicsTime < _greenHoldSeconds && authorTime > _shortestLevelWorthLights)
		{
			return _greenStage;
		}

		return _noLights;
	}

	private void Adopt(TMP_Text label)
	{
		if (_borrowed.ContainsKey(label))
		{
			return;
		}

		float fontSize = FullSize(label);

		Logger.LogDebug(
			$"RaceTimeDisplay: The game's clock said size {label.fontSize:F1}, full size is {fontSize:F1}, " +
			$"auto sizing {label.enableAutoSizing}."
		);
		_borrowed[label] = new LabelState(
			label.overflowMode,
			label.enableAutoSizing,
			fontSize,
			label.enableWordWrapping,
			label.spriteAsset,
			label.alignment,
			label.transform.localScale,
			label.transform.localPosition
		);

		label.overflowMode = TextOverflowModes.Overflow;

		label.enableWordWrapping = false;

		label.enableAutoSizing = false;

		label.alignment = TextAlignmentOptions.Top;
	}

	/// <summary>
	///     One click per lamp and a different one on the release, played on the edge so a stage that lasts half a
	///     second does not turn into a drum roll.
	/// </summary>
	private void Announce(int stage)
	{
		if (stage == _lastStage)
		{
			return;
		}

		_lastStage = stage;

		try
		{
			PlayStage(stage);
		}
		catch (Exception e)
		{
			Logger.LogWarning($"RaceTimeDisplay: Could not play the start light sound: {e.Message}");
		}
	}

	/// <summary>
	///     Taking the label and then dressing it, in that order: what the label had is written down first, or the
	///     sprite asset put on it a moment later is what <see cref="GiveBack" /> would hand back to the game.
	/// </summary>
	private void Borrow(TMP_Text label)
	{
		Adopt(label);
		Dress(label);
		Size(label);
	}

	/// <summary>A medal taken, said once per finish: the author time loud, a new gold a little quieter.</summary>
	private void Celebrate()
	{
		Level level = ActiveRun.Ctx.CurrentLevel;

		if (level == _celebratedLevel && level.Attempt == _celebratedAttempt)
		{
			return;
		}

		_celebratedLevel = level;
		_celebratedAttempt = level.Attempt;

		try
		{
			PlayMedal(ActiveRun.Ctx);
		}
		catch (Exception e)
		{
			Logger.LogWarning($"RaceTimeDisplay: Could not play the medal sound: {e.Message}");
		}
	}

	/// <summary>
	///     What a row is labelled with: the medal itself where the game's art and the label are both there for it,
	///     and the letters it used to say where they are not.
	/// </summary>
	private string Cell(int medal, string text, string textHex, string spriteHex)
	{
		if (!_sprites)
		{
			return Paint(text.PadRight(_labelWidth), textHex);
		}

		return MedalSpriteAsset.Tag(medal, spriteHex) + _besideSprite;
	}

	/// <summary>What is left until the medal is gone. One that any finish takes is never gone, so its name stands there instead.</summary>
	private string Chase(string cell, double elapsed, double target)
	{
		if (target >= TimeFormatter.NoLimit)
		{
			return Row(cell, _noSign, _anyTimeWords.PadRight(_timeWidth), _safeHex);
		}

		string paceHex = PaceHex(elapsed, target);

		return Row(cell, Paint(_minusSign, paceHex), TimeFormatter.FormatTime(target - elapsed), paceHex);
	}

	/// <summary>
	///     The whole block, always written in full: the clock and the medal still in reach. Both rows are the same
	///     width, so centered they stay flush.
	/// </summary>
	private string Compose(int stage, float physicsTime, double elapsed, double goldTime, double authorTime)
	{
		if (Finished)
		{
			return "";
		}

		bool countingDown = stage != _noLights && physicsTime < 0f;
		double run = Math.Max(0d, elapsed);

		double last = _goldOwned ? authorTime : goldTime;
		bool gone = !countingDown && last > 0d && run >= last;

		return Mono(
			ClockRow(countingDown, countingDown ? -physicsTime : run, gone) + "\n" +
			MedalRows(countingDown, run, goldTime, authorTime)
		);
	}

	private void Draw()
	{
		PlayerManager manager = PlayerManager.Instance;

		if (manager == null || manager.currentMaster == null)
		{
			return;
		}

		GameMaster master = manager.currentMaster;

		if (master.restartDebouce)
		{
			Foreshadow();
			return;
		}

		List<ReadyToReset> players = master.PlayersReady;

		if (players == null || players.Count == 0 || master.setupScript == null)
		{
			return;
		}

		LevelScriptableObject level = master.setupScript.GlobalLevel;

		if (level == null)
		{
			return;
		}

		ReadyToReset player = players[0];

		if (player == null || player.ticker == null || player.screenPointer == null)
		{
			return;
		}

		float physicsTime = master.currentLevelPhysicsTime;
		int stage = HuntsTarget ? Stage(physicsTime, level.TimeAuthor) : _noLights;

		Announce(stage);
		Rearm(physicsTime);
		Signal(stage, physicsTime);
		DrawStopwatch(player, stage, physicsTime);
	}

	/// <summary>
	///     The clock itself, which the game has back while the Stopwatch is off, and for what is still driven after the hunt.
	///     The start lights and the attempt stay.
	/// </summary>
	private void DrawStopwatch(ReadyToReset player, int stage, float physicsTime)
	{
		TMP_Text label = player.screenPointer.elapsedTime;

		if (label == null)
		{
			return;
		}

		if (!Plugin.Instance.MyConfig.ShowStopwatch.Value || (ActiveRun.Ctx.IsOver && !Finished))
		{
			GiveBack();
			return;
		}

		if (!label.isActiveAndEnabled && !_borrowed.ContainsKey(label))
		{
			return;
		}

		Borrow(label);
		_label = label;

		double elapsed = Elapsed(player);
		double target = ActiveRun.Ctx.CurrentLevel.TargetTime;
		double skip = ActiveRun.Ctx.CurrentLevel.SkipTime;

		Mourn(elapsed, target);

		label.text = Compose(stage, physicsTime, elapsed, skip, target);

		Judge(player);
	}

	/// <summary>
	///     Asks for the medals every frame rather than once, and asks on behalf of the label that is about to be
	///     written rather than on behalf of the session.
	/// </summary>
	private void Dress(TMP_Text label)
	{
		_sprites = _medals.Install(label);
	}

	private double Elapsed(ReadyToReset player)
	{
		if (Finished)
		{
			return ActiveRun.Ctx.LastRunTime;
		}

		return player.ticker.GetTicker();
	}

	/// <summary>The attempt with its lights off while the level restarts, so it is there before the first light.</summary>
	private void Foreshadow()
	{
		Level level = ActiveRun.Ctx.CurrentLevel;

		if (level == null || !HuntsTarget)
		{
			return;
		}

		int attempt = level.Attempt + 1;

		// A respawn after the last attempt loses the level.
		if (Settings.AttemptLimit > 0 && attempt > Settings.AttemptLimit)
		{
			return;
		}

		_banner.Draw(attempt, Settings.AttemptLimit, LevelLine(), false, _noLights, 1f);
	}

	/// <summary>
	///     Handing the labels back includes handing back their sprite assets, so the next run has to be dressed
	///     again from scratch.
	/// </summary>
	private void GiveBack()
	{
		_verdict.Restore();
		_sprites = false;
		_label = null;

		foreach (KeyValuePair<TMP_Text, LabelState> entry in _borrowed)
		{
			if (entry.Key == null)
			{
				continue;
			}

			entry.Key.overflowMode = entry.Value.Overflow;
			entry.Key.fontSize = entry.Value.FontSize;
			entry.Key.enableAutoSizing = entry.Value.AutoSizing;
			entry.Key.enableWordWrapping = entry.Value.WordWrapping;
			entry.Key.spriteAsset = entry.Value.SpriteAsset;
			entry.Key.alignment = entry.Value.Alignment;
			entry.Key.transform.localScale = entry.Value.Scale;
			entry.Key.transform.localPosition = entry.Value.Position;
		}

		_borrowed.Clear();
	}

	/// <summary>A row nobody can see, so the one below it does not climb a line when it appears.</summary>
	private string HiddenRow()
	{
		return Row(
			Cell(MedalSpriteAsset.Of(Settings.Goal), Settings.GoalLabel, _hiddenHex, _hiddenHex),
			_noSign,
			TimeFormatter.FormatTime(0d),
			_hiddenHex
		);
	}

	private void Judge(ReadyToReset player)
	{
		if (!ActiveRun.Ctx.IsOver && !ActiveRun.Ctx.HasFinish)
		{
			_spawned = false;
		}

		if (_dismissed)
		{
			return;
		}

		if (!Finished)
		{
			_verdict.Rest();
			return;
		}

		Report(player);

		if (ActiveRun.Ctx.InvalidRunTime >= 0d)
		{
			return;
		}

		Celebrate();
	}

	/// <summary>Like on a film's slate: "Level 12  -  02:10", the time spent on it in the color of the player's times.</summary>
	private string LevelLine()
	{
		AthCtx ctx = ActiveRun.Ctx;
		string time = TimeFormatter.FormatDuration((int)(ctx.CurrentLevel?.GetPlayDuration().TotalMilliseconds ?? 0d));

		return $"Level {Math.Max(1, ctx.LevelNumber)}  -  <color={Color.ToHex(Color.HudStyle.Text.Yours)}>{time}</color>";
	}

	/// <summary>The one medal still in reach, and nothing once there is none.</summary>
	private string MedalRows(bool countingDown, double elapsed, double goldTime, double authorTime)
	{
		if (countingDown || goldTime <= 0d || authorTime <= 0d)
		{
			return HiddenRow();
		}

		if (elapsed < authorTime)
		{
			return Chase(AuthorCell, elapsed, authorTime);
		}

		if (_goldOwned || elapsed >= goldTime)
		{
			return HiddenRow();
		}

		return Chase(GoldCell, elapsed, goldTime);
	}

	/// <summary>The author time going past, said once.</summary>
	private void Mourn(double elapsed, double authorTime)
	{
		if (_missedAuthor || authorTime <= 0d || elapsed < authorTime || Finished || ActiveRun.Ctx.IsOver)
		{
			return;
		}

		_missedAuthor = true;

		try
		{
			_sounds.Missed();
		}
		catch (Exception e)
		{
			Logger.LogWarning($"RaceTimeDisplay: Could not play the missed author time: {e.Message}");
		}
	}

	private void OnPlayerSpawned()
	{
		_spawned = true;
		_dismissed = false;
		_verdict.Restore();
	}

	/// <summary>The last stretch breathes between the two warning colors rather than sitting on one.</summary>
	private string PaceHex(double elapsed, double target)
	{
		int pace = Pace(elapsed / target);

		Sound(pace);

		if (pace == _paceSafe)
		{
			return _safeHex;
		}

		if (pace == _paceClose)
		{
			return _closeHex;
		}

		return Hex(Color32.Lerp(Color.HudStyle.Status.Close, Color.HudStyle.Status.Alert, Pulse()));
	}

	private void PlayMedal(AthCtx ctx)
	{
		switch (ctx.LastRunMedalStatus)
		{
			case LevelStatus.Target:
				_sounds.Author();
				break;

			case LevelStatus.Second when ctx.LastRunMedalWasNew:
				_sounds.Gold();
				break;
		}
	}

	/// <summary>Two pips as the medal gets tight, four quicker ones as it is about to be gone.</summary>
	private void PlayPace(int pace)
	{
		if (pace == _paceClose)
		{
			_sounds.Warning();

			return;
		}

		if (pace == _paceCritical)
		{
			_sounds.Alert();
		}
	}

	private void PlayStage(int stage)
	{
		switch (stage)
		{
			case _allRed:
			case _allAmber:
				_sounds.Lamp();
				break;

			case _greenStage:
				_sounds.Go();
				break;
		}
	}

	/// <summary>A new attempt is a new warning, and the countdown running is what says one has begun.</summary>
	private void Rearm(float physicsTime)
	{
		if (physicsTime >= 0f)
		{
			return;
		}

		_verdict.Restore();
		_grinding = ActiveRun.Ctx.CurrentLevel.IsStopped;
		_lastPace = _paceSafe;
		_missedAuthor = false;
		_goldOwned = ActiveRun.Ctx.CurrentLevel.SecondAcquired;
		_attempt = ActiveRun.Ctx.CurrentLevel.Attempt + 1;
	}

	/// <summary>The finish on the Finish Panel, or in the game's own texts while that is off.</summary>
	private void Report(ReadyToReset player)
	{
		if (!Plugin.Instance.MyConfig.ShowFinishPanel.Value)
		{
			_verdict.Restore();
			return;
		}

		_verdict.Draw(player, ActiveRun.Ctx);
	}

	/// <summary>Between two starts the banner is gone. The HUD Editor keeps it up on green, to see and pick it.</summary>
	private void RestBanner()
	{
		_warnedOfLast = false;

		if (!Plugin.Instance.Services.AdjustUi.Edits)
		{
			_banner.Hide();
			return;
		}

		_banner.Draw(Math.Max(1, _attempt), Settings.AttemptLimit, LevelLine(), true, _greenStage, 1f);
	}

	private void Restore()
	{
		_banner.Hide();
		GiveBack();
	}

	/// <summary>
	///     The attempt and the lights, full through the countdown and a moment longer, then fading out. The new attempt
	///     rolls in when the light turns amber, a level's first one at once, as there is no number before it. Nothing once a
	///     start is no attempt at the target any more.
	/// </summary>
	private void Signal(int stage, float physicsTime)
	{
		if (!HuntsTarget)
		{
			RestBanner();
			return;
		}

		float alpha = Mathf.Clamp01(1f - (physicsTime - _staySeconds) / _fadeSeconds);

		if (alpha <= 0f)
		{
			RestBanner();
			return;
		}

		int limit = Settings.AttemptLimit;
		float rollAt = _attempt > 1 ? _amberAt : 0f;
		bool rolled = physicsTime >= 0f || _countdownSeconds + physicsTime >= rollAt;

		_banner.Draw(_attempt, limit, LevelLine(), rolled, stage, alpha);

		if (!rolled)
		{
			return;
		}

		WarnOfLast(limit);
	}

	/// <summary>
	///     The label as big and as far from its place as the Stopwatch's settings say, every frame so a change shows
	///     at once.
	/// </summary>
	private void Size(TMP_Text label)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		LabelState original = _borrowed[label];
		Vector3 offset = new(config.StopwatchOffsetX.Value, -config.StopwatchOffsetY.Value, 0f);
		Vector3 stretch = new(UiScale.Factor(config.StopwatchWidth.Value), UiScale.Factor(config.StopwatchHeight.Value), 1f);

		label.fontSize = original.FontSize * _fontScale * UiScale.Factor(config.StopwatchFont.Value);
		label.transform.localScale = Vector3.Scale(original.Scale, stretch) * UiScale.Factor(config.StopwatchScale.Value);
		label.transform.localPosition = original.Position + offset;
	}

	/// <summary>One tone as each step is entered, and none while it lasts.</summary>
	private void Sound(int pace)
	{
		if (pace == _lastPace)
		{
			return;
		}

		_lastPace = pace;

		try
		{
			PlayPace(pace);
		}
		catch (Exception e)
		{
			Logger.LogWarning($"RaceTimeDisplay: Could not play the warning: {e.Message}");
		}
	}

	/// <summary>
	///     The number turns red on the last of several attempts, with a tone and a word on the Hunt Bar. Where a level only ever
	///     gives one, there is nothing to warn of.
	/// </summary>
	private void WarnOfLast(int limit)
	{
		if (_warnedOfLast || limit <= 1 || _attempt != limit || ActiveRun.Ctx.DuelLost)
		{
			return;
		}

		_warnedOfLast = true;
		_sounds.FinalAttempt();
		RunMessage.LastAttempt();
	}
}
