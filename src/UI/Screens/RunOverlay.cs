using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.States.Ath.States;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The hunt as a bar across the top: the hour in the middle, the hunt to its left, the level to its right,
///     and the controls underneath while the pointer is in use. Folds to its first line while driving - see
///     <see cref="Stage" />.
/// </summary>
public class RunOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Bar";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	private const float _widthFraction = 0.58f;
	private const float _minWidth = 640f;
	private const float _maxWidth = 1180f;

	/// <summary>How tall the middle tile is, in rows.</summary>
	private const float _tileRows = 1.9f;

	private const float _badgeAspect = 16f / 9f;

	/// <summary>How tall the timeline under the bar is, in rows.</summary>
	private const float _timelineRows = 0.16f;

	/// <summary>How big the hour is on the tile in the middle, as a multiple of the theme's text.</summary>
	private const float _clockSize = 1.6f;

	/// <summary>How long the full bar stays up once the zeepkists are released, so restarts do not flicker it.</summary>
	private const float _settleSeconds = 3f;

	/// <summary>How far a fold or a side has to have come before its rows change over.</summary>
	private const float _swapAt = 0.5f;

	private const string _by = " by ";

	private const string _attempts = " attempts";

	private const string _best = "best ";

	private const string _gold = "gold ";

	private const string _owned = "taken";

	private const int _left = 0;

	private const int _right = 1;

	/// <summary>Open or shut in a fifth of a second: too fast to wait for, too slow to be a jump cut.</summary>
	private const float _slideSeconds = 0.2f;

	/// <summary>One blink a second, lit for most of it. A recording light, not a turn signal.</summary>
	private const float _blinkOnFraction = 0.6f;

	/// <summary>Pixels the pointer has to travel in a frame before it counts as having been moved.</summary>
	private const float _motionThreshold = 1.5f;

	/// <summary>How long a still pointer stays "just used" before the controls go away again.</summary>
	private const float _restSeconds = 2.5f;

	private readonly MedalArt _medals;

	/// <summary>How far each half of the bar has come open, 0 shut and 1 out. See <see cref="Sides" />.</summary>
	private readonly float[] _sides = new float[2];

	/// <summary>The attempt the bar last saw, so it can tell a respawn from a frame.</summary>
	private int _attempt;

	private float _contentHeight;

	/// <summary>How much of the bar is showing, 0 minimal and 1 full.</summary>
	private float _full = 1f;

	private bool _mouseOverWindow;

	private Vector3 _pointer;

	/// <summary>The earliest the bar may start folding away, which is what the settle is made of.</summary>
	private float _shrinkAt;

	private float _stirred;

	private bool _wasDriving;

	public RunOverlay(MedalArt medals)
	{
		_medals = medals;
	}

	/// <summary>Starting a hunt arms the bar; the first level is what puts it on screen.</summary>
	public AthController ActiveRun
	{
		get;
		set
		{
			field = value;

			if (value != null)
			{
				Visible = true;
			}
		}
	}

	public bool Visible { get; set; }

	public void OnZeepGUI(ImGui gui)
	{
		if (!Visible)
		{
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"RunOverlay: Draw failed, hiding it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	/// <summary>The window is sized from what was drawn in it last frame, because it needs its rect up front.</summary>
	private void Draw(ImGui gui)
	{
		AthController run = ActiveRun;
		RunHudView view = RunHudView.ForFrame(run);

		if (view == null)
		{
			return;
		}

		bool stirred = PointerActive();
		bool full = Stage(run, stirred) >= _swapAt;

		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);
		float height = Height(gui);
		ImRect rect = new(screen.X + (screen.W - width) * 0.5f, screen.Top - height, width, height);

		Sides(gui, rect);

		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags))
		{
			return;
		}

		try
		{
			DrawBar(gui, view, full);
			DrawControls(gui, run, view, stirred);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The hunt, the hour and the level side by side, the timeline under them.</summary>
	private void DrawBar(ImGui gui, RunHudView view, bool full)
	{
		float tileHeight = gui.GetRowHeight() * _tileRows;
		float tileWidth = tileHeight * _badgeAspect;
		float wing = (gui.GetLayoutWidth() - tileWidth - gui.Style.Layout.Spacing * 2f) * 0.5f;

		gui.BeginHorizontal();

		gui.BeginVertical(wing);
		DrawHunt(gui, view, full);
		gui.EndVertical();

		DrawRunTime(gui, view, tileWidth, tileHeight);

		gui.BeginVertical(wing);
		DrawLevel(gui, view, full);
		gui.EndVertical();

		gui.EndHorizontal();

		if (!full)
		{
			return;
		}

		UiWidgets.Timeline(gui, gui.AddLayoutRect(gui.GetLayoutWidth(), gui.GetRowHeight() * _timelineRows),
			view.Timeline);
	}

	/// <summary>The controls, while a hand is on the pointer. The pointer steers nothing in a racing game.</summary>
	private static void DrawControls(ImGui gui, AthController run, RunHudView view, bool stirred)
	{
		if (!stirred)
		{
			return;
		}

		gui.Separator();
		ControlPanel.Draw(gui, run, view);
	}

	/// <summary>The hour, in the middle, with the light that says it is running.</summary>
	private static void DrawRunTime(ImGui gui, RunHudView view, float width, float height)
	{
		float light = height * 0.3f;
		ImTextSettings clock = new(gui.Style.Layout.TextSize * _clockSize, 0.5f, 0.5f);

		gui.Text(view.TimeLeft.AsSpan(), in clock, view.TimeColour, gui.AddLayoutRect(width - light, height));
		DrawLive(gui, gui.AddLayoutRect(light, height), view.Running);
	}

	/// <summary>
	///     The dot a live broadcast puts in the corner: on for most of every second, hard edges both ways.
	///     Unscaled time, so the game slowing down cannot stretch the second.
	/// </summary>
	private static void DrawLive(ImGui gui, ImRect rect, bool running)
	{
		ImRect dot = new(rect.X, rect.Center.y - rect.W * 0.5f, rect.W, rect.W);

		if (!running)
		{
			UiIcons.Draw(gui, dot, UiIcon.Stop, Color.Style.Status.Warning);

			return;
		}

		if (Time.unscaledTime % 1f > _blinkOnFraction)
		{
			return;
		}

		gui.Canvas.Circle(dot.Center, dot.H * 0.25f, Color.Style.Status.Alert);
	}

	/// <summary>
	///     The left wing: what the hour has bought, and what the next skip would cost it. A third row comes down
	///     while the pointer is over this half - see <see cref="Sides" />.
	/// </summary>
	private void DrawHunt(ImGui gui, RunHudView view, bool full)
	{
		float third = (gui.GetLayoutWidth() - gui.Style.Layout.Spacing * 2f) / 3f;
		float row = gui.GetRowHeight();

		gui.BeginHorizontal();
		DrawMedalCount(gui, third, row, _medals.Author, view.AuthorMedals, Color.Zeepkist.Medal.Author);
		DrawMedalCount(gui, third, row, _medals.Gold, view.GoldMedals, Color.Zeepkist.Medal.Gold);
		DrawMedalCount(gui, third, row, _medals.OhNo, view.Penalties, Color.Style.Status.Penalty);
		gui.EndHorizontal();

		if (!full)
		{
			return;
		}

		gui.Text(view.SkipType.AsSpan(), view.SkipCostColour);
		DrawRunDetail(gui, view);
	}

	/// <summary>The medal, then how many of it. A zero is drawn muted.</summary>
	private static void DrawMedalCount(ImGui gui, float width, float height, Texture2D medal, int count,
		Color32 colour)
	{
		Color32 tint = count == 0 ? Color.Style.Text.Muted : colour;
		ImTextSettings settings = new(gui.Style.Layout.TextSize * 1.5f, 0f, 0.5f);

		gui.BeginHorizontal(width, height);
		DrawMedal(gui, medal, height);
		gui.Text(UiNumbers.Text(count).AsSpan(), in settings, tint);
		gui.EndHorizontal();
	}

	/// <summary>The game's own medal art, or nothing where the mod has not got a copy of it yet.</summary>
	private static void DrawMedal(ImGui gui, Texture2D medal, float size)
	{
		if (medal == null)
		{
			return;
		}

		gui.Image(medal, new ImSize(size, size), true);
	}

	/// <summary>The hunt as a whole: levels played, attempts, and how much of the hour went on penalties.</summary>
	private void DrawRunDetail(ImGui gui, RunHudView view)
	{
		if (_sides[_left] < _swapAt)
		{
			return;
		}

		gui.Text($"{view.LevelsPlayed} levels   {view.TotalAttempts} attempts   {view.TimeLostToPenalties} lost"
			.AsSpan(), Color.Style.Text.Muted);
	}

	/// <summary>
	///     The right wing: the level being driven, always named because the game's own name is hidden, and what
	///     it is costing.
	/// </summary>
	private void DrawLevel(ImGui gui, RunHudView view, bool full)
	{
		float row = gui.GetRowHeight();

		gui.Text((view.LevelName + _by + view.Author).AsSpan(), Color.Style.Surface.White, false,
			ImTextOverflow.Ellipsis);

		gui.BeginHorizontal();
		DrawMedal(gui, _medals.Author, row);
		gui.Text(view.AuthorTime.AsSpan(), Color.Zeepkist.Medal.Author);
		gui.AddSpacing();
		DrawMedal(gui, _medals.Gold, row);
		gui.Text((view.GoldOwned ? _owned : view.GoldTime).AsSpan(),
			view.GoldOwned ? Color.Style.Status.Positive : Color.Zeepkist.Medal.Gold);
		gui.EndHorizontal();

		if (!full)
		{
			return;
		}

		DrawSpread(gui, view.Attempts + _attempts, view.LevelTime);
		DrawLevelDetail(gui, view);
	}

	/// <summary>The level in detail: your best on it, and the gold time.</summary>
	private void DrawLevelDetail(ImGui gui, RunHudView view)
	{
		if (_sides[_right] < _swapAt)
		{
			return;
		}

		DrawSpread(gui, _gold + view.GoldTime, _best + view.PersonalBest);
	}

	/// <summary>Two muted words on one line, the first at its left edge and the second at its right.</summary>
	private static void DrawSpread(ImGui gui, string left, string right)
	{
		ImTextSettings end = new(gui.Style.Layout.TextSize, 1f);

		gui.BeginHorizontal();
		gui.Text(left.AsSpan(), Color.Style.Text.Muted);
		gui.Text(right.AsSpan(), in end, Color.Style.Text.Muted);
		gui.EndHorizontal();
	}

	/// <summary>
	///     How much of the bar is showing: it folds after <see cref="_settleSeconds" /> of driving and comes back
	///     the instant driving stops. A moving mouse counts as not driving.
	/// </summary>
	private float Stage(AthController run, bool stirred)
	{
		bool driving = !stirred && run?.CurrentLeafState is StateAthWaitingForFinish;

		if (driving != _wasDriving || Respawned(run))
		{
			_wasDriving = driving;
			_shrinkAt = Time.unscaledTime + _settleSeconds;
		}

		float step = Time.unscaledDeltaTime / _slideSeconds;

		if (!driving)
		{
			_full = Mathf.Clamp01(_full + step);

			return _full;
		}

		if (Time.unscaledTime < _shrinkAt)
		{
			return _full;
		}

		_full = Mathf.Clamp01(_full - step);

		return _full;
	}

	/// <summary>Opens whichever half of the bar the pointer is over: left is the hunt, right is the level.</summary>
	private void Sides(ImGui gui, ImRect bar)
	{
		Vector2 pointer = gui.Input.MousePosition;
		bool inside = bar.Contains(pointer);

		Open(_left, inside && pointer.x < bar.Center.x);
		Open(_right, inside && pointer.x >= bar.Center.x);
	}

	private void Open(int side, bool wanted)
	{
		float step = Time.unscaledDeltaTime / _slideSeconds;

		_sides[side] = Mathf.Clamp01(_sides[side] + (wanted ? step : -step));
	}

	/// <summary>
	///     Whether a new attempt has begun since the last frame. A respawn brings the full bar back up until
	///     driving resumes.
	/// </summary>
	private bool Respawned(AthController run)
	{
		int attempt = run?.Ctx.CurrentLevel?.Attempt ?? 0;

		if (attempt == _attempt)
		{
			return false;
		}

		_attempt = attempt;
		_full = 1f;

		return true;
	}

	/// <summary>Whether the pointer has been used lately - the controls' signal.</summary>
	private bool PointerActive()
	{
		Vector3 now = Input.mousePosition;
		bool moved = (now - _pointer).sqrMagnitude > _motionThreshold * _motionThreshold;

		_pointer = now;

		if (moved)
		{
			_stirred = Time.unscaledTime;
		}

		return Time.unscaledTime - _stirred < _restSeconds;
	}

	/// <summary>What the window has to be to hold what was drawn in it last frame. It has no title bar.</summary>
	private float Height(ImGui gui)
	{
		float content = _contentHeight > 0f ? _contentHeight : gui.GetRowHeight() * 4f;

		return content + UiMetrics.ContentPadding(gui) + UiMetrics.Slack(gui);
	}
}
