using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The ATH Quick Menu: holding respawn fills a bar, and once it is full a ring of tiles opens around Drive in the
///     middle of the screen - Skip, Quick Reset, Pause, Restart and Broken, evenly spaced. The stick points at a tile
///     and letting go of respawn does it; with the stick let go, that is Drive, which only closes the menu. B closes.
/// </summary>
public class QuickMenu : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Quick Menu";

	/// <summary>The bar has a window of its own, so Imui never mixes up its size with the menu's.</summary>
	private const string _barTitle = "ATH Quick Menu Bar";

	private const string _barLabel = "QUICK MENU";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing | ImWindowFlag.NoMoving |
	                                          ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton;

	/// <summary>A tap only respawns and shows nothing. The bar comes up once the press is clearly a hold, in seconds.</summary>
	private const float _showFrom = 0.2f;

	private const float _barWidthFraction = 0.2f;

	private const float _barRows = 1.4f;

	/// <summary>How far down the screen the bar sits, as a share of its height.</summary>
	private const float _barDownFraction = 0.72f;

	/// <summary>How tall one tile is, in rows.</summary>
	private const float _tileRows = 2.4f;

	/// <summary>How far the ring's tiles sit from the middle, in tiles - far enough that two neighbors do not touch.</summary>
	private const float _ringTiles = 1.5f;

	/// <summary>The gap between a tile's edge and the rect it was given, as a share of the tile.</summary>
	private const float _tileGap = 0.06f;

	/// <summary>The first tile sits at the top; the rest follow clockwise, this far apart - five tiles, evenly spaced.</summary>
	private const float _top = 90f;

	private const float _step = 72f;

	/// <summary>How dark the disc behind the tiles is.</summary>
	private const float _discOpacity = 0.7f;

	/// <summary>Respawn was let go: the next frame does the tile the stick points at.</summary>
	private bool _letGo;

	private bool _mouseOverWindow;

	/// <summary>The run the menu is open on, or null while it is closed.</summary>
	private AthController _run;

	public AthController ActiveRun { get; set; }

	public bool Visible => _run != null;

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (ActiveRun == null)
		{
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"QuickMenu: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Close();
		}
	}

	public void Open(AthController run)
	{
		_run = run;
		_letGo = false;
		UiFocus.Reset();
	}

	/// <summary>The hold that opened the menu is over: what the stick points at is done.</summary>
	public void LetGo()
	{
		if (!Visible)
		{
			return;
		}

		_letGo = true;
	}

	private void Draw(ImGui gui)
	{
		if (Visible)
		{
			DrawOpen(gui);
			return;
		}

		DrawHold(gui);
	}

	/// <summary>The bar that fills while respawn is held.</summary>
	private void DrawHold(ImGui gui)
	{
		float progress = ActiveRun.RespawnHold.Progress;

		if (!ActiveRun.CanSkipOnHold || progress * RespawnHold.HoldSeconds < _showFrom)
		{
			return;
		}

		InWindow(gui, _barTitle, BarRect(gui), rect => DrawBar(gui, rect, progress));
	}

	/// <summary>The menu, unless the level it was opened on is gone or the ATH Menu went up over it.</summary>
	private void DrawOpen(ImGui gui)
	{
		if (!_run.CanSkipOnHold || Plugin.Instance.Services.Menu.Visible)
		{
			Close();
			return;
		}

		InWindow(gui, _windowTitle, MenuRect(gui), rect => DrawMenu(gui, rect));
	}

	/// <summary>A window with nothing of its own showing, so only what <paramref name="content" /> draws is seen.</summary>
	private void InWindow(ImGui gui, string title, ImRect rect, Action<ImRect> content)
	{
		ImStyleWindow previous = gui.Style.Window;

		gui.Style.Window.Box.BackColor = Color.clear;
		gui.Style.Window.Box.BorderThickness = 0f;

		try
		{
			DrawWindow(gui, title, rect, content);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	private void DrawWindow(ImGui gui, string title, ImRect rect, Action<ImRect> content)
	{
		bool open = true;

		if (!gui.BeginWindow(title, ref open, ref _mouseOverWindow, rect, _windowFlags))
		{
			return;
		}

		try
		{
			content(rect);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>The tiles, with the stick pointing into them. Letting go of respawn always closes the menu.</summary>
	private void DrawMenu(ImGui gui, ImRect rect)
	{
		bool letGo = _letGo;

		_letGo = false;
		UiFocus.BeginAiming(gui, letGo);

		try
		{
			DrawTiles(gui, rect);
			UiFocus.Aim(rect.Center);
		}
		finally
		{
			UiFocus.End(gui);
		}

		if (!letGo || !Visible)
		{
			return;
		}

		Close();
	}

	/// <summary>Drive in the middle, then the things the menu can do on the ring around it, clockwise from the top.</summary>
	private void DrawTiles(ImGui gui, ImRect rect)
	{
		if (UiFocus.Cancelled)
		{
			Close();
			return;
		}

		RunHudView view = RunHudView.ForFrame(_run);
		bool counting = ControlPanel.Counting(view);
		AthController run = _run;
		float tile = TileSize(rect);

		gui.Canvas.Circle(rect.Center, rect.W * 0.5f, UiWindow.Back(gui, _discOpacity));

		if (UiWidgets.IconTile(gui, Tile(rect.Center, tile), UiIcon.Play, "Drive", Color.Style.Action.Resume, true))
		{
			Close();
			return;
		}

		if (UiWidgets.IconTile(gui, Around(rect, tile, 0), UiIcon.Skip, "Skip", Color.Style.Action.Skip,
			    ControlPanel.Racing(view)))
		{
			Hide();
			run.SkipFromQuickMenu();
			return;
		}

		DrawQuickReset(gui, Around(rect, tile, 1));

		if (UiWidgets.IconTile(gui, Around(rect, tile, 2), UiIcon.Pause, "Pause", Color.Style.Action.Pause, counting))
		{
			Hide();
			run.PauseRun();
			return;
		}

		if (UiWidgets.IconTile(gui, Around(rect, tile, 3), UiIcon.Restart, "Restart", Color.Style.Action.Restart,
			    true))
		{
			Hide();
			AthRequests.Restart();
			return;
		}

		if (!UiWidgets.IconTile(gui, Around(rect, tile, 4), UiIcon.Warning, "Broken", Color.Style.Action.Broken,
			    counting))
		{
			return;
		}

		Hide();
		AthRequests.SkipBroken();
	}

	/// <summary>Quick Reset on or off. Pressing it flips the setting.</summary>
	private static void DrawQuickReset(ImGui gui, ImRect rect)
	{
		ConfigEntry<bool> quickReset = Plugin.Instance.MyConfig.QuickReset;
		UiIcon icon = quickReset.Value ? UiIcon.Check : UiIcon.Stop;
		Color32 accent = quickReset.Value ? Color.Style.Action.Resume : Color.Style.Action.Stop;

		if (!UiWidgets.IconTile(gui, rect, icon, "Quick Reset", accent, true))
		{
			return;
		}

		quickReset.Value = !quickReset.Value;
	}

	/// <summary>Closed without doing anything: the clock runs on as if the menu had never opened.</summary>
	private void Close()
	{
		AthController run = _run;

		Hide();
		run?.CloseQuickMenu();
	}

	/// <summary>Closed for one of its actions, which takes the clock from here.</summary>
	private void Hide()
	{
		_run = null;
	}

	/// <summary>The track, the fill from the left, and the word over both.</summary>
	private static void DrawBar(ImGui gui, ImRect rect, float progress)
	{
		float radius = rect.H * 0.5f;
		ImRect fill = new(rect.X, rect.Y, Mathf.Max(rect.H, rect.W * progress), rect.H);

		gui.Canvas.Rect(rect, Color.Style.Surface.Track, radius);
		gui.Canvas.Rect(fill, Color.Style.Action.Skip, radius);
		UiText.Centre(gui, _barLabel, Color.Style.Surface.White, rect, gui.Style.Layout.TextSize);
	}

	private static ImRect BarRect(ImGui gui)
	{
		ImRect screen = UiScreen.Full(gui);
		float width = screen.W * _barWidthFraction;
		float height = gui.GetRowHeight() * _barRows;

		return new ImRect(screen.X + (screen.W - width) * 0.5f, screen.Top - screen.H * _barDownFraction - height * 0.5f,
			width, height);
	}

	/// <summary>A square in the middle of the screen, wide enough for the ring and the tiles on it.</summary>
	private static ImRect MenuRect(ImGui gui)
	{
		ImRect screen = UiScreen.Full(gui);
		float size = gui.GetRowHeight() * _tileRows * (_ringTiles * 2f + 1f);

		return new ImRect(screen.X + (screen.W - size) * 0.5f, screen.Y + (screen.H - size) * 0.5f, size, size);
	}

	private static float TileSize(ImRect menu)
	{
		return menu.W / (_ringTiles * 2f + 1f);
	}

	/// <summary>The <paramref name="place" />th tile on the ring, counted clockwise from the top.</summary>
	private static ImRect Around(ImRect menu, float tile, int place)
	{
		float radians = (_top - _step * place) * Mathf.Deg2Rad;
		Vector2 offset = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * (tile * _ringTiles);

		return Tile(menu.Center + offset, tile);
	}

	/// <summary>One tile around <paramref name="center" />, with a gap around it.</summary>
	private static ImRect Tile(Vector2 center, float tile)
	{
		float size = tile * (1f - _tileGap * 2f);

		return new ImRect(center.x - size * 0.5f, center.y - size * 0.5f, size, size);
	}
}
