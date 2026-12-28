using System;
using System.Collections.Generic;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     ATH's buttons in the game's own pause menu, above Continue, each in its action's color: the ATH Menu when the
///     settings want it, and during a run its quick access: Autoskip, then Pause, Restart and End Hunt as icons side by side - the
///     last two act only once held -
///     then Skip and Broken side by side. Skip shows what it would cost right now. The clock keeps running while the
///     menu is open; Skip and Pause hand that time back, and so do the settings, which open on a break. During a
///     break the menu opens over the level's picture, and Pause turns into Resume.
/// </summary>
public class PauseMenuButtons
{
	private const string _rowName = "ATH Row";

	/// <summary>What stays empty between the buttons in the row, in the menu's own units.</summary>
	private const float _gap = 8f;

	/// <summary>How far Autoskip darkens toward black while it is disabled.</summary>
	private const float _offShade = 0.5f;

	/// <summary>The rows added above Continue, top to bottom.</summary>
	private readonly List<GameObject> _rows = [];

	private GenericButton _athMenu;

	/// <summary>The row of the ATH Menu button, which has a setting of its own.</summary>
	private GameObject _athMenuRow;

	private GenericButton _autoskip;

	private GenericButton _broken;

	/// <summary>The level's clock was running when the menu opened, so the time since then was counted.</summary>
	private bool _clockRan;

	private GenericButton _end;

	/// <summary>The pause menu the buttons were added to. A new scene brings a new one.</summary>
	private PauseMenuUI _menu;

	/// <summary>When the menu opened, in the clock's own terms.</summary>
	private DateTime _openedAt;

	private GenericButton _pause;

	private GenericButton _restart;

	private GenericButton _skip;

	public IHuntRun ActiveRun { get; set; }

	private static bool AutoskipOn => Plugin.Instance.MyConfig.Autoskip.Value != AutoskipMode.Disabled;

	/// <summary>Adds the buttons the first time this menu opens, then shows them as the run stands right now.</summary>
	public void OnOpen(PauseMenuUI menu)
	{
		_openedAt = DateTime.Now;
		_clockRan = ActiveRun?.Ctx.CurrentLevel?.IsTiming == true;

		try
		{
			Add(menu);
			Refresh();
			LeaveHiddenButton(menu);
			ShowBackdrop(menu);
		}
		catch (Exception e)
		{
			Logger.LogError($"PauseMenuButtons: Could not show the ATH buttons: {e.Message}\n{e.StackTrace}");
		}
	}

	/// <summary>
	///     The settings are about to open: a run that can pause takes its break first, so nothing is driven or
	///     finished behind them. Photo mode closes the menus it opens over, so it has to come before the settings.
	/// </summary>
	public void OnSettings()
	{
		RunHudView view = RunHudView.ForFrame(ActiveRun);

		if (view == null || view.DrivingLastAttempt || !CanPause(view))
		{
			return;
		}

		Pause();
	}

	/// <summary>Closes the game's pause menu, when the break ends with it still open.</summary>
	public void Close()
	{
		if (_menu == null || !_menu.IsOpen)
		{
			return;
		}

		_menu.Close(true);
	}

	/// <summary>Opens the game's pause menu over the break, which has Resume in it.</summary>
	public void OpenOverBreak()
	{
		PauseMenuUI menu = _menu != null ? _menu : Object.FindObjectOfType<PauseMenuUI>(true);

		if (menu == null)
		{
			Logger.LogWarning("PauseMenuButtons: No pause menu to open over the break.");
			return;
		}

		menu.Open(true);
	}

	/// <summary>Takes the buttons out of the pause menu, when ATH is turned off.</summary>
	public void Dispose()
	{
		foreach (GameObject row in _rows)
		{
			if (row == null)
			{
				continue;
			}

			Object.Destroy(row);
		}

		_rows.Clear();
		_menu = null;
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
		Transform anchor = menu.ContinueHolder.transform;

		_athMenu = Above(holder, anchor, "ATH Menu", UiIcon.Flag, Color.HudZeepkist.Medal.Author, OpenAthMenu);
		_athMenuRow = _rows[_rows.Count - 1];
		_autoskip = Above(holder, anchor, AutoskipLabel(), AutoskipIcon(), AutoskipColor(), NextAutoskip);

		Transform controls = Row(holder, anchor);

		_pause = IconInRow(holder, controls, "ATH Pause", UiIcon.Pause, Color.Style.Action.Pause, Pause);
		_restart = IconInRow(holder, controls, "ATH Restart", UiIcon.Restart, Color.Style.Action.Restart, Restart);
		_end = IconInRow(holder, controls, "ATH End Hunt", UiIcon.Stop, Color.Style.Action.Stop, End);

		HoldButton.Add(_restart, "Hold Restart to restart the hunt", Restart);
		HoldButton.Add(_end, "Hold End to end the hunt", End);

		Transform skips = Row(holder, anchor);

		_skip = InRow(holder, skips, "ATH Skip", UiIcon.Skip, Color.Style.Action.Skip, Skip);
		_broken = InRow(holder, skips, "ATH Broken", UiIcon.Warning, Color.Style.Action.Broken, Broken);

		Link(menu.ContinueButton, [_athMenu, _autoskip, _pause, _skip]);
		LinkRow([_pause, _restart, _end], _autoskip, _skip);
		LinkRow([_skip, _broken], _pause, menu.ContinueButton);
		ClearLabels([_skip, _broken, _autoskip, _athMenu]);
		Report(anchor);
	}

	/// <summary>
	///     The ATH Menu as its setting says. The run's rows only during a run, photo mode too, each button only clickable
	///     when its action makes sense right now.
	/// </summary>
	private void Refresh()
	{
		RunHudView view = RunHudView.ForFrame(ActiveRun);
		bool visible = view != null && Plugin.Instance.MyConfig.PauseMenuQuickaccess.Value;

		foreach (GameObject row in _rows)
		{
			row.SetActive(visible);
		}

		_athMenuRow.SetActive(ShowsAthMenu(view != null));

		if (!visible)
		{
			return;
		}

		_skip.disabled = !ControlPanel.CanSkip(view);
		_broken.disabled = !ControlPanel.Counting(view);
		_pause.disabled = !view.Paused && !CanPause(view);
		GameButtons.Icon(_pause, view.Paused ? UiIcon.Play : UiIcon.Pause);
		GameButtons.Paint(_pause, view.Paused ? Color.Style.Action.Resume : Color.Style.Action.Pause);
		_restart.disabled = !view.Controls;
		_end.disabled = !view.Controls;
		ShowAutoskip();
		ShowSkip(view);
	}

	/// <summary>Never on a level tested from the editor: there, one step up from Continue goes back to the editor.</summary>
	private bool ShowsAthMenu(bool hunting)
	{
		bool online = GameStateObserver.IsInOnlineLobby;

		return Plugin.Instance.MyConfig.PauseMenuButton.Value switch
		{
			PauseMenuButtonMode.Always => online || !_menu.GlobalLevel.IsTestLevel,
			PauseMenuButtonMode.OnlyOnHunt => hunting,
			PauseMenuButtonMode.OnlyAsHost => GameStateObserver.IsLobbyHost,
			PauseMenuButtonMode.OnlyInOnline => online,
			_ => false
		};
	}

	/// <summary>The game selects the last used button again, which may be one that has been hidden since.</summary>
	private static void LeaveHiddenButton(PauseMenuUI menu)
	{
		GenericNavigator navigator = menu.GetComponentInChildren<GenericNavigator>();

		if (navigator == null || navigator.currentButton.gameObject.activeInHierarchy)
		{
			return;
		}

		navigator.GoToNewButton(menu.ContinueButton);
	}

	/// <summary>
	///     A copy of Photo Mode's holder right above Continue, under the rows added before it. Being a copy, the
	///     menu's layout gives it the same height as every other row.
	/// </summary>
	private GenericButton Above(Transform holder, Transform anchor, string label, UiIcon icon, Color colour,
		UnityAction click)
	{
		GameObject copy = Object.Instantiate(holder.gameObject, holder.parent);

		Place(copy.transform, anchor);

		return Dress(copy, label, icon, colour, click);
	}

	/// <summary>
	///     An emptied copy of Photo Mode's holder right above Continue, so it is as tall as the others, laying its
	///     buttons side by side with equal widths.
	/// </summary>
	private Transform Row(Transform holder, Transform anchor)
	{
		GameObject row = Object.Instantiate(holder.gameObject, holder.parent);

		row.name = _rowName;
		Empty(row.transform);
		Place(row.transform, anchor);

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

	/// <summary>A copy of Photo Mode's holder in the row, taking one equal share of its width.</summary>
	private static GenericButton InRow(Transform holder, Transform row, string label, UiIcon icon, Color colour,
		UnityAction click)
	{
		GameObject copy = Object.Instantiate(holder.gameObject, row);

		Share(copy);

		return Dress(copy, label, icon, colour, click);
	}

	/// <summary>Like <see cref="InRow" />, with the icon alone: three words side by side do not fit.</summary>
	private static GenericButton IconInRow(Transform holder, Transform row, string label, UiIcon icon, Color colour,
		UnityAction click)
	{
		GenericButton button = InRow(holder, row, label, icon, colour, click);

		GameButtons.IconOnly(button, icon);

		return button;
	}

	/// <summary>Right above Continue, which every row before it pushed down, so the rows keep their order.</summary>
	private void Place(Transform row, Transform anchor)
	{
		row.SetSiblingIndex(anchor.GetSiblingIndex());
		_rows.Add(row.gameObject);
	}

	private static void Empty(Transform row)
	{
		for (int i = row.childCount - 1; i >= 0; i--)
		{
			Object.DestroyImmediate(row.GetChild(i).gameObject);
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
	///     Up from Continue runs through the new rows to whatever came before it; each row is entered through its
	///     first button. The game's navigator steps over hidden buttons along the same direction, so the chain also
	///     holds outside a run.
	/// </summary>
	private static void Link(GenericButton continueButton, List<GenericButton> column)
	{
		GenericButton above = continueButton.up;
		GenericButton last = column[column.Count - 1];

		Chain(column);
		column[0].up = above;
		last.down = continueButton;
		continueButton.up = last;

		if (above == null || above.down != continueButton)
		{
			return;
		}

		above.down = column[0];
	}

	private static void Chain(List<GenericButton> column)
	{
		for (int i = 1; i < column.Count; i++)
		{
			column[i - 1].down = column[i];
			column[i].up = column[i - 1];
		}
	}

	/// <summary>Left and right within a row, and up and down out of it from every one of its buttons.</summary>
	private static void LinkRow(List<GenericButton> row, GenericButton above, GenericButton below)
	{
		for (int i = 0; i < row.Count; i++)
		{
			row[i].up = above;
			row[i].down = below;
			row[i].left = i > 0 ? row[i - 1] : null;
			row[i].right = i < row.Count - 1 ? row[i + 1] : null;
		}
	}

	/// <summary>The pause menu's layout lives in the scene, not in code: this says once how it took the new rows.</summary>
	private static void Report(Transform holder)
	{
		Transform panel = holder.parent;
		LayoutGroup layout = panel.GetComponent<LayoutGroup>();

		Logger.LogDebug($"PauseMenuButtons: Continue's holder '{holder.name}' is row {holder.GetSiblingIndex()} "
		                + $"of {panel.childCount} in '{panel.name}', "
		                + $"arranged by {(layout == null ? "nothing but its anchors" : layout.GetType().Name)}, "
		                + $"with {holder.childCount} children.");
	}

	private void ShowAutoskip()
	{
		GameButtons.Label(_autoskip, AutoskipLabel());
		GameButtons.Icon(_autoskip, AutoskipIcon());
		GameButtons.Paint(_autoskip, AutoskipColor());
	}

	private static UiIcon AutoskipIcon()
	{
		return AutoskipOn ? UiIcon.Check : UiIcon.Stop;
	}

	private static Color AutoskipColor()
	{
		Color on = Color.Style.Action.Resume;

		return AutoskipOn ? on : Color.Lerp(on, Color.black, _offShade);
	}

	/// <summary>What the skip costs right now, in the color the Run Bar gives that price.</summary>
	private void ShowSkip(RunHudView view)
	{
		GameButtons.Label(_skip, $"{view.SkipLabel}: {view.NextSkip}");
		GameButtons.Icon(_skip, SkipIcon(view.NextSkipKind));
		GameButtons.Paint(_skip, view.SkipCostColour);
	}

	/// <summary>A skull when the skip costs time or ends the run, the skip arrow when it is free.</summary>
	private static UiIcon SkipIcon(SkipKind kind)
	{
		return kind == SkipKind.Penalty || kind == SkipKind.EndsRun ? UiIcon.Skull : UiIcon.Skip;
	}

	private static string AutoskipLabel()
	{
		return $"Autoskip: {SettingsRows.AutoskipName(Plugin.Instance.MyConfig.Autoskip.Value)}";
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

	/// <summary>The time the menu was open goes back on the clock, if the clock ran.</summary>
	private void Refund(IHuntRun run)
	{
		Level level = run?.Ctx.CurrentLevel;

		if (level == null || !_clockRan)
		{
			return;
		}

		level.Refund(DateTime.Now - _openedAt);
	}

	private static bool CanPause(RunHudView view)
	{
		return ControlPanel.Counting(view) && view.PauseAllowed && !view.Paused;
	}

	/// <summary>Closes the pause menu and opens the ATH Menu in its place.</summary>
	private void OpenAthMenu()
	{
		Leave();
		Plugin.Instance.Services.Menu.Visible = true;
	}

	private void Skip()
	{
		LeaveWithRefund()?.SkipLevel();
	}

	private void Broken()
	{
		Leave();
		AthRequests.SkipBroken();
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

		ControlPanel.TogglePause(run);
	}

	/// <summary>The level's picture behind the menu during a break.</summary>
	private void ShowBackdrop(PauseMenuUI menu)
	{
		if (ActiveRun?.Ctx.IsPaused != true)
		{
			return;
		}

		Plugin.Instance.Services.Backdrop.Show(menu, LevelThumbnails.Get(ActiveRun.Ctx.CurrentLevel?.LevelUid));
	}

	private void Restart()
	{
		Leave();
		AthRequests.Restart();
	}

	private void End()
	{
		Leave();
		AthRequests.Stop();
	}

	/// <summary>Goes on to the setting's next value and keeps the menu open, so it can be read off the button.</summary>
	private void NextAutoskip()
	{
		ConfigEntry<AutoskipMode> autoskip = Plugin.Instance.MyConfig.Autoskip;

		autoskip.Value = autoskip.Value switch
		{
			AutoskipMode.OnRespawn => AutoskipMode.OnSuccess,
			AutoskipMode.OnSuccess => AutoskipMode.Disabled,
			_ => AutoskipMode.OnRespawn
		};
		ShowAutoskip();
	}
}
