using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     ATH's buttons on two <see cref="PauseMenuPanel" />s beside the game's pause menu, each in its action's color. Left
///     what belongs to ATH: the ATH Menu when the settings want it, and during a hunt Autoskip and Move HUD. Right what the hunt can
///     do now: Skip and Broken, then Pause, Restart and End Hunt as icons - the last two act only once held - over its
///     <see cref="PauseMenuRules" />. Skip shows what it would cost right now. The clock keeps running while the
///     menu is open; Skip and Pause hand that time back, and so do the settings, which open on a break. During a
///     break the menu opens over the level's picture, and Pause turns into Resume.
/// </summary>
public class PauseMenuButtons
{
	private const string _rowName = "ATH Row";

	/// <summary>How bright a button may be under its white word.</summary>
	private const float _brightestBack = 0.42f;

	private const string _athTitle = "ATH";

	private const string _huntTitle = "Hunt";

	/// <summary>How many rows of buttons each panel has with all of them on.</summary>
	private const int _panelRows = 2;

	/// <summary>What stays empty between the buttons in the row, in the menu's own units.</summary>
	private const float _gap = 8f;

	/// <summary>How far Autoskip darkens toward black while it is disabled.</summary>
	private const float _offShade = 0.5f;

	private GenericButton _athMenu;

	private PauseMenuPanel _athPanel;

	private GenericButton _autoskip;

	private GenericButton _broken;

	/// <summary>The level's clock was running when the menu opened, so the time since then was counted.</summary>
	private bool _clockRan;

	private GenericButton _end;

	private PauseMenuPanel _huntPanel;

	private PauseMenuLinks _links;

	/// <summary>The pause menu the buttons were added to. A new scene brings a new one.</summary>
	private PauseMenuUI _menu;

	private GenericButton _moveHud;

	/// <summary>When the menu opened, in the clock's own terms.</summary>
	private DateTime _openedAt;

	private GenericButton _pause;

	private GenericButton _restart;

	private GenericButton _skip;

	public IHuntRun ActiveRun { get; set; }

	/// <summary>Where the hunt's rules go while the menu shows its buttons, or null.</summary>
	public RectTransform RulesRoom => _menu != null && _menu.IsOpen && _huntPanel?.Shown == true ? _huntPanel.Room : null;

	private static bool AutoskipOn => Plugin.Instance.MyConfig.Autoskip.Value != AutoskipMode.Disabled;

	/// <summary>Closes the game's pause menu, when the break ends with it still open.</summary>
	public void Close()
	{
		if (_menu == null || !_menu.IsOpen)
		{
			return;
		}

		_menu.Close(true);
	}

	/// <summary>Takes the buttons out of the pause menu, when ATH is turned off.</summary>
	public void Dispose()
	{
		_links?.Restore();
		_athPanel?.Destroy();
		_huntPanel?.Destroy();
		SelectedMark.Remove(_menu);
		_links = null;
		_athPanel = null;
		_huntPanel = null;
		_menu = null;
	}

	/// <summary>Adds the buttons the first time this menu opens, then shows them as the run stands right now.</summary>
	public void OnOpen(PauseMenuUI menu)
	{
		_openedAt = DateTime.Now;
		_clockRan = ActiveRun?.Ctx.CurrentLevel?.IsTiming == true;

		try
		{
			Add(menu);
			ShowBreak(menu);
			Refresh();
			StartInMenu(menu);
			ShowBackdrop(menu);
		}
		catch (Exception e)
		{
			Logger.LogError($"PauseMenuButtons: Could not show the ATH buttons: {e.Message}\n{e.StackTrace}");
		}
	}

	/// <summary>
	///     The settings are about to open: a run that can pause takes its break first, so nothing is driven or
	///     finished behind them. Photo mode closes the menus it opens over, so it has to come before the settings. Not in a
	///     duel, where a break takes both players.
	/// </summary>
	public void OnSettings()
	{
		RunHudView view = RunHudView.ForFrame(ActiveRun);

		if (view == null || ActiveRun.Ctx.Settings.Duel || view.DrivingLastAttempt || !CanPause(view))
		{
			return;
		}

		Pause();
	}

	/// <summary>Opens the game's pause menu over the break. False when the scene has none.</summary>
	public bool OpenOverBreak()
	{
		PauseMenuUI menu = _menu != null ? _menu : Object.FindObjectOfType<PauseMenuUI>(true);

		if (menu == null)
		{
			return false;
		}

		menu.Open(true);

		return true;
	}

	/// <summary>Shows or hides everything of ATH in a pause menu already open, once its UI was hidden or came back.</summary>
	public void Redraw()
	{
		if (_menu == null || !_menu.IsOpen)
		{
			return;
		}

		Refresh();
		StartInMenu(_menu);
		ShowBackdrop(_menu);
	}

	private static Color AutoskipColor()
	{
		Color on = Color.Style.Action.Resume;

		return AutoskipOn ? on : Color.Lerp(on, Color.black, _offShade);
	}

	private static UiIcon AutoskipIcon()
	{
		return AutoskipOn ? UiIcon.Check : UiIcon.Stop;
	}

	private static string AutoskipLabel()
	{
		return $"Autoskip: {SettingsRows.AutoskipName(Plugin.Instance.MyConfig.Autoskip.Value)}";
	}

	/// <summary>Closes the pause menu and lets the player drag the HUD around at once.</summary>
	/// <summary>The color dark enough for the white word on it.</summary>
	private static Color Backing(Color color)
	{
		float brightness = color.grayscale;

		return brightness <= _brightestBack ? color : Color.Lerp(Color.black, color, _brightestBack / brightness);
	}

	private static bool CanPause(RunHudView view)
	{
		return ControlPanel.Counting(view) && view.PauseAllowed && !view.Paused;
	}

	/// <summary>The labels only know where the icons ended up once the menu has laid out the new rows.</summary>
	private static void ClearLabels(List<GenericButton> buttons)
	{
		Canvas.ForceUpdateCanvases();

		foreach (GenericButton button in buttons)
		{
			GameButtons.ClearLabel(button);
		}
	}

	/// <summary>
	///     Turns a copy of Photo Mode's holder into an ATH button in the given color. The copy starts with Photo
	///     Mode's clicks, links and disabled state, so all three are replaced.
	/// </summary>
	private static GenericButton Dress(GameObject copy, string label, UiIcon icon, Color colour, UnityAction click)
	{
		copy.name = label;

		GenericButton button = copy.GetComponentInChildren<GenericButton>(true);

		GameButtons.Label(button, label);
		GameButtons.Icon(button, icon);
		GameButtons.Paint(button, colour);
		button.disabled = false;
		button.onClick = new UnityEvent();
		button.onClick.AddListener(click);

		return button;
	}

	private static void Empty(Transform row)
	{
		for (int i = row.childCount - 1; i >= 0; i--)
		{
			Object.DestroyImmediate(row.GetChild(i).gameObject);
		}
	}

	/// <summary>Like <see cref="InRow" />, with the icon alone: three words side by side do not fit.</summary>
	private static GenericButton IconInRow(
		Transform holder,
		Transform row,
		string label,
		UiIcon icon,
		Color colour,
		UnityAction click
	)
	{
		GenericButton button = InRow(holder, row, label, icon, colour, click);

		GameButtons.IconOnly(button, icon);

		return button;
	}

	/// <summary>A copy of Photo Mode's holder in the row, taking one equal share of its width.</summary>
	private static GenericButton InRow(
		Transform holder,
		Transform row,
		string label,
		UiIcon icon,
		Color colour,
		UnityAction click
	)
	{
		GameObject copy = Object.Instantiate(holder.gameObject, row);

		Share(copy);

		return Dress(copy, label, icon, colour, click);
	}

	/// <summary>The holder a button that has its row to itself sits in.</summary>
	private static GameObject RowOf(GenericButton button)
	{
		return button.transform.parent.gameObject;
	}

	/// <summary>One equal share of its row's width.</summary>
	private static void Share(GameObject button)
	{
		LayoutElement element = button.GetComponent<LayoutElement>();

		if (element == null)
		{
			element = button.AddComponent<LayoutElement>();
		}

		element.minWidth = 0f;
		element.preferredWidth = 0f;
		element.flexibleWidth = 1f;
	}

	private static void ShowRow(GenericButton button, bool on)
	{
		RowOf(button).SetActive(on);
	}

	/// <summary>A skull when the skip costs time or ends the run, a broken heart for a life, the skip arrow when it is free.</summary>
	private static UiIcon SkipIcon(SkipKind kind)
	{
		return kind switch
		{
			SkipKind.Penalty or SkipKind.EndsRun => UiIcon.Skull,
			SkipKind.Life => UiIcon.Heartbreak,
			SkipKind.Broken => UiIcon.Warning,
			_ => UiIcon.Skip,
		};
	}

	private void Add(PauseMenuUI menu)
	{
		if (_menu == menu)
		{
			return;
		}

		Dispose();
		_menu = menu;

		Transform holder = menu.PhotoModeHolder.transform;

		_athPanel = new PauseMenuPanel(menu, _athTitle, PauseMenuPanel.Left, false);
		_athMenu = OwnRow(holder, "ATH Menu", UiIcon.Flag, Color.HudZeepkist.Medal.Author, OpenAthMenu);
		_autoskip = OwnRow(holder, AutoskipLabel(), AutoskipIcon(), AutoskipColor(), NextAutoskip);
		_moveHud = OwnRow(holder, "Move HUD", UiIcon.Sliders, Color.Style.Action.Skip, MoveHud);

		_huntPanel = new PauseMenuPanel(menu, _huntTitle, PauseMenuPanel.Right, true);

		Transform skips = Row(holder);

		_skip = InRow(holder, skips, "Skip", UiIcon.Skip, Color.Style.Action.Skip, Skip);
		_broken = InRow(holder, skips, "Broken", UiIcon.Warning, Color.Style.Action.Broken, Broken);

		Transform controls = Row(holder);

		_pause = IconInRow(holder, controls, "ATH Pause", UiIcon.Pause, Color.Style.Action.Pause, Pause);
		_restart = IconInRow(holder, controls, "ATH Restart", UiIcon.Restart, Color.Style.Action.Restart, Restart);
		_end = IconInRow(holder, controls, "ATH End Hunt", UiIcon.Stop, Color.Style.Action.Stop, End);

		HoldButton.Add(_restart, "Hold Restart to restart the hunt", Restart);
		HoldButton.Add(_end, "Hold End to end the hunt", End);

		_links = new PauseMenuLinks(menu, _athPanel, _huntPanel);
		_athPanel.Fit(_panelRows);
		_huntPanel.Fit(_panelRows);
		ClearLabels([_skip, _broken, _autoskip, _athMenu, _moveHud]);

		foreach (GenericButton button in menu.GetComponentsInChildren<GenericButton>(true))
		{
			SelectedMark.Add(button);
		}
	}

	/// <summary>The rows of the left panel that are on, one button each.</summary>
	private List<List<GenericButton>> AthRows()
	{
		List<List<GenericButton>> rows = [[_athMenu], [_autoskip], [_moveHud]];

		return rows.Where(row => RowOf(row[0]).activeSelf).ToList();
	}

	private void Broken()
	{
		Leave();
		AthRequests.SkipBroken();
	}

	private void End()
	{
		Leave();
		AthRequests.Stop();
	}

	/// <summary>Closes the pause menu first, which gives the game its time and its navigator back.</summary>
	private IHuntRun Leave()
	{
		_menu.Close(true);

		return ActiveRun;
	}

	/// <summary>Like <see cref="Leave" />, and the time the menu was open goes back on the clock.</summary>
	private IHuntRun LeaveWithRefund()
	{
		IHuntRun run = Leave();

		Refund(run);

		return run;
	}

	private void MoveHud()
	{
		Leave();
		AthRequests.MoveHud();
	}

	/// <summary>Goes on to the setting's next value and keeps the menu open, so it can be read off the button.</summary>
	private void NextAutoskip()
	{
		Plugin.Instance.MyConfig.NextAutoskip();
		ShowAutoskip();
	}

	/// <summary>Closes the pause menu and opens the ATH Menu in its place.</summary>
	private void OpenAthMenu()
	{
		Leave();
		Plugin.Instance.Services.Menu.Visible = true;
	}

	/// <summary>A copy of Photo Mode's holder as a row of its own on the left panel, under the rows added before it.</summary>
	private GenericButton OwnRow(Transform holder, string label, UiIcon icon, Color colour, UnityAction click)
	{
		GameObject copy = Object.Instantiate(holder.gameObject, _athPanel.Rows);

		copy.SetActive(true);

		return Dress(copy, label, icon, colour, click);
	}

	/// <summary>
	///     Closes the menu first, so the game's menu stack holds it only once when the break opens it again over
	///     photo mode.
	/// </summary>
	private void Pause()
	{
		IHuntRun run = LeaveWithRefund();

		if (run == null)
		{
			return;
		}

		run.TogglePause();
	}

	/// <summary>
	///     The ATH Menu as its setting says, everything else only during a hunt, photo mode too. A duel always skips by itself,
	///     so it has no Autoskip to choose, and a break has no HUD to move.
	/// </summary>
	private void Refresh()
	{
		RunHudView view = RunHudView.ForFrame(ActiveRun);
		bool visible = view != null && Plugin.Instance.MyConfig.PauseMenuHuntButtons.Value && !UiSwitch.Hidden;

		if (visible)
		{
			ShowHunt(view);
		}

		ShowRow(_athMenu, ShowsAthMenu(view != null));
		ShowRow(_autoskip, visible && !ActiveRun.Ctx.Settings.Duel);
		ShowRow(_moveHud, visible && !view.Paused);

		List<List<GenericButton>> left = AthRows();
		List<List<GenericButton>> right = visible ? [[_skip, _broken], [_pause, _restart, _end]] : [];

		_athPanel.Show(left.Count);
		_huntPanel.Show(right.Count);
		_links.Link(left, right);
	}

	/// <summary>The time the menu was open goes back on the clock, if the clock ran. In a duel it is spent.</summary>
	private void Refund(IHuntRun run)
	{
		Level level = run?.Ctx.CurrentLevel;

		if (level == null || !_clockRan || run.Ctx.Settings.Duel)
		{
			return;
		}

		level.Refund(DateTime.Now - _openedAt);
	}

	private void Restart()
	{
		Leave();
		AthRequests.Restart();
	}

	/// <summary>An emptied copy of Photo Mode's holder on the right panel, laying its buttons side by side with equal widths.</summary>
	private Transform Row(Transform holder)
	{
		GameObject row = Object.Instantiate(holder.gameObject, _huntPanel.Rows);

		row.name = _rowName;
		Empty(row.transform);
		row.SetActive(true);

		HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();

		if (layout == null)
		{
			layout = row.AddComponent<HorizontalLayoutGroup>();
		}

		layout.spacing = _gap;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = true;

		return row.transform;
	}

	private void ShowAutoskip()
	{
		GameButtons.Label(_autoskip, AutoskipLabel());
		GameButtons.Icon(_autoskip, AutoskipIcon());
		GameButtons.Paint(_autoskip, AutoskipColor());
	}

	/// <summary>The level's picture behind the menu during a break.</summary>
	private void ShowBackdrop(PauseMenuUI menu)
	{
		if (UiSwitch.Hidden)
		{
			Plugin.Instance.Services.Backdrop.Hide();
			return;
		}

		if (ActiveRun?.Ctx.IsPaused != true)
		{
			return;
		}

		Plugin.Instance.Services.Backdrop.Show(menu, LevelThumbnails.Get(ActiveRun.Ctx.CurrentLevel?.LevelUid));
	}

	/// <summary>
	///     A break has no Photo Mode, as it holds the camera itself. The game would leave the menu by that button, so
	///     Escape and B go by Continue instead.
	/// </summary>
	private void ShowBreak(PauseMenuUI menu)
	{
		bool onBreak = ActiveRun?.Ctx.IsPaused == true;

		menu.PhotoModeHolder.SetActive(!onBreak);

		if (!onBreak)
		{
			return;
		}

		GenericNavigator navigator = menu.GetComponentInChildren<GenericNavigator>();

		if (navigator == null)
		{
			return;
		}

		navigator.SetCancelButton(menu.ContinueButton);
	}

	/// <summary>Each of the hunt's buttons only clickable when its action makes sense right now.</summary>
	private void ShowHunt(RunHudView view)
	{
		_skip.disabled = !ControlPanel.CanSkip(view);
		_broken.disabled = !ControlPanel.Counting(view);
		_pause.disabled = !view.Paused && !CanPause(view);
		GameButtons.Icon(_pause, view.Paused ? UiIcon.Play : UiIcon.Pause);
		GameButtons.Paint(_pause, view.Paused ? Color.Style.Action.Resume : Color.Style.Action.Pause);
		_restart.disabled = !view.CanRestart;
		_end.disabled = !view.Controls;
		ShowAutoskip();
		ShowSkip(view);
	}

	/// <summary>What the skip costs right now, in the color the Hunt Bar gives that price.</summary>
	private void ShowSkip(RunHudView view)
	{
		GameButtons.Label(_skip, $"{view.SkipLabel}: {view.NextSkip}");
		GameButtons.Icon(_skip, SkipIcon(view.NextSkipKind));
		GameButtons.Paint(_skip, Backing(view.SkipCostColour));
	}

	/// <summary>Never on a level tested from the editor.</summary>
	private bool ShowsAthMenu(bool hunting)
	{
		if (UiSwitch.Hidden)
		{
			return false;
		}

		bool online = GameStateObserver.IsInOnlineLobby;

		return Plugin.Instance.MyConfig.PauseMenuButton.Value switch
		{
			PauseMenuButtonMode.Always => online || !_menu.GlobalLevel.IsTestLevel,
			PauseMenuButtonMode.OnlyOnHunt => hunting,
			PauseMenuButtonMode.OnlyAsHost => GameStateObserver.IsLobbyHost,
			PauseMenuButtonMode.OnlyInOnline => online,
			_ => false,
		};
	}

	private void Skip()
	{
		LeaveWithRefund()?.SkipLevel();
	}

	/// <summary>
	///     The game selects the last used button again. The menu always opens on one of its own, never on a panel or
	///     on one that has been hidden since.
	/// </summary>
	private void StartInMenu(PauseMenuUI menu)
	{
		GenericNavigator navigator = menu.GetComponentInChildren<GenericNavigator>();

		if (navigator == null)
		{
			return;
		}

		GenericButton current = navigator.currentButton;

		if (current.gameObject.activeInHierarchy && !_athPanel.Holds(current) && !_huntPanel.Holds(current))
		{
			return;
		}

		navigator.GoToNewButton(menu.ContinueButton);
	}
}
