using System;
using System.Collections.Generic;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Screens;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>
///     The run's actions as buttons in the game's own pause menu, under Photo Mode, each in its Run Controls color
///     and icon: Skip, Broken, then Pause, Restart and End Hunt side by side, then Quick Reset. The clock keeps
///     running while the menu is open; Skip and Pause hand that time back.
/// </summary>
public class PauseMenuButtons
{
	private const string _rowName = "ATH Row";

	/// <summary>What stays empty between the buttons in the row, in the menu's own units.</summary>
	private const float _gap = 8f;

	/// <summary>The rows added under Photo Mode, top to bottom.</summary>
	private readonly List<GameObject> _rows = [];

	private GenericButton _broken;

	/// <summary>The level's clock was running when the menu opened, so the time since then was counted.</summary>
	private bool _clockRan;

	/// <summary>The pause menu the buttons were added to. A new scene brings a new one.</summary>
	private PauseMenuUI _menu;

	/// <summary>When the menu opened, in the clock's own terms.</summary>
	private DateTime _openedAt;

	private GenericButton _pause;

	private GenericButton _quickReset;

	private GenericButton _skip;

	public AthController ActiveRun { get; set; }

	/// <summary>Adds the buttons the first time this menu opens, then shows them as the run stands right now.</summary>
	public void OnOpen(PauseMenuUI menu)
	{
		_openedAt = DateTime.Now;
		_clockRan = ActiveRun?.Ctx.CurrentLevel?.IsTiming == true;

		try
		{
			Add(menu);
			Refresh();
		}
		catch (Exception e)
		{
			Logger.LogError($"PauseMenuButtons: Could not show the ATH buttons: {e.Message}\n{e.StackTrace}");
		}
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

		_skip = Clone(holder, Below(holder), "ATH Skip", UiIcon.Skip, Color.Style.Action.Skip, Skip);
		_broken = Clone(holder, Below(holder), "ATH Broken", UiIcon.Warning, Color.Style.Action.Broken, Broken);

		Transform row = Row(holder);

		_pause = Clone(holder, row, "Pause", UiIcon.Pause, Color.Style.Action.Pause, Pause);
		GenericButton restart = Clone(holder, row, "Restart", UiIcon.Restart, Color.Style.Action.Restart, Restart);
		GenericButton end = Clone(holder, row, "End Hunt", UiIcon.Stop, Color.Style.Action.Stop, End);

		_quickReset = Clone(holder, Below(holder), QuickResetLabel(), QuickResetIcon(), QuickResetColor(),
			FlipQuickReset);

		Link(menu.PhotoModeButton, [_skip, _broken, _pause, _quickReset]);
		LinkRow([_pause, restart, end], _broken, _quickReset);
		Report(holder);
	}

	/// <summary>Shown only during a run, and each one only clickable when its action makes sense right now.</summary>
	private void Refresh()
	{
		bool visible = ActiveRun != null;

		foreach (GameObject row in _rows)
		{
			row.SetActive(visible);
		}

		if (!visible)
		{
			return;
		}

		RunHudView view = RunHudView.ForFrame(ActiveRun);

		_skip.disabled = !ControlPanel.Racing(view);
		_broken.disabled = !ControlPanel.Counting(view);
		_pause.disabled = !ControlPanel.Counting(view);
		ShowQuickReset();
	}

	/// <summary>A new, empty row under the ones added before it, for one button.</summary>
	private Transform Below(Transform holder)
	{
		GameObject row = new(_rowName, typeof(RectTransform));
		RectTransform rect = row.GetComponent<RectTransform>();

		Place(rect, holder);
		Fit(rect, holder as RectTransform);
		Stretch(row);

		return rect;
	}

	/// <summary>A new row under the ones added before it, laying its buttons side by side with equal widths.</summary>
	private Transform Row(Transform holder)
	{
		GameObject row = new(_rowName, typeof(RectTransform), typeof(HorizontalLayoutGroup));
		RectTransform rect = row.GetComponent<RectTransform>();
		HorizontalLayoutGroup layout = row.GetComponent<HorizontalLayoutGroup>();

		Place(rect, holder);
		Fit(rect, holder as RectTransform);

		layout.spacing = _gap;
		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = true;

		return rect;
	}

	private void Place(RectTransform row, Transform holder)
	{
		row.SetParent(holder.parent, false);
		row.SetSiblingIndex(holder.GetSiblingIndex() + _rows.Count + 1);
		_rows.Add(row.gameObject);
	}

	/// <summary>
	///     A copy of Photo Mode's holder in <paramref name="row" />. The copy starts with Photo Mode's clicks, links
	///     and disabled state, so all three are replaced.
	/// </summary>
	private static GenericButton Clone(Transform holder, Transform row, string label, UiIcon icon, Color color,
		UnityAction click)
	{
		GameObject copy = Object.Instantiate(holder.gameObject, row);

		copy.name = label;
		Share(copy);

		GenericButton button = copy.GetComponentInChildren<GenericButton>(true);

		GameButtons.Label(button, label);
		GameButtons.Icon(button, icon);
		GameButtons.Paint(button, color);
		button.disabled = false;
		button.onClick = new UnityEvent();
		button.onClick.AddListener(click);

		return button;
	}

	/// <summary>
	///     The row stands where a copy of Photo Mode's holder would: the same anchors, and the same height if a
	///     <c>LayoutGroup</c> places the menu's rows.
	/// </summary>
	private static void Fit(RectTransform row, RectTransform holder)
	{
		row.anchorMin = holder.anchorMin;
		row.anchorMax = holder.anchorMax;
		row.pivot = holder.pivot;
		row.anchoredPosition = holder.anchoredPosition;
		row.sizeDelta = holder.sizeDelta;

		LayoutElement mine = Element(row.gameObject);
		LayoutElement theirs = holder.GetComponent<LayoutElement>();

		if (theirs == null)
		{
			mine.preferredHeight = holder.rect.height;

			return;
		}

		mine.minHeight = theirs.minHeight;
		mine.preferredHeight = theirs.preferredHeight;
		mine.flexibleHeight = theirs.flexibleHeight;
		mine.flexibleWidth = theirs.flexibleWidth;
	}

	/// <summary>A row of one fills it with its button, the way the row of three does.</summary>
	private static void Stretch(GameObject row)
	{
		HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();

		layout.childControlWidth = true;
		layout.childControlHeight = true;
		layout.childForceExpandWidth = true;
		layout.childForceExpandHeight = true;
	}

	/// <summary>One equal share of its row's width.</summary>
	private static void Share(GameObject button)
	{
		LayoutElement element = Element(button);

		element.minWidth = 0f;
		element.preferredWidth = 0f;
		element.flexibleWidth = 1f;
	}

	private static LayoutElement Element(GameObject target)
	{
		LayoutElement element = target.GetComponent<LayoutElement>();

		if (element == null)
		{
			return target.AddComponent<LayoutElement>();
		}

		return element;
	}

	/// <summary>
	///     Down from Photo Mode runs through the new rows to whatever came after it before; the row of three is
	///     entered through its first button. The game's navigator steps over hidden buttons along the same direction,
	///     so the chain also holds outside a run.
	/// </summary>
	private static void Link(GenericButton photoMode, List<GenericButton> column)
	{
		GenericButton below = photoMode.down;
		GenericButton above = photoMode;

		foreach (GenericButton button in column)
		{
			above.down = button;
			button.up = above;
			above = button;
		}

		above.down = below;

		if (below == null || below.up != photoMode)
		{
			return;
		}

		below.up = above;
	}

	/// <summary>Left and right within the row of three, and up and down out of it from every one of them.</summary>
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

		Logger.LogInfo($"PauseMenuButtons: Photo Mode's holder '{holder.name}' is row {holder.GetSiblingIndex()} "
		               + $"of {panel.childCount} in '{panel.name}', "
		               + $"arranged by {(layout == null ? "nothing but its anchors" : layout.GetType().Name)}, "
		               + $"with {holder.childCount} children.");
	}

	private void ShowQuickReset()
	{
		GameButtons.Label(_quickReset, QuickResetLabel());
		GameButtons.Icon(_quickReset, QuickResetIcon());
		GameButtons.Paint(_quickReset, QuickResetColor());
	}

	private static UiIcon QuickResetIcon()
	{
		return Plugin.Instance.MyConfig.QuickReset.Value ? UiIcon.Check : UiIcon.Stop;
	}

	private static Color QuickResetColor()
	{
		return Plugin.Instance.MyConfig.QuickReset.Value ? Color.Style.Action.Resume : Color.Style.Action.Stop;
	}

	private static string QuickResetLabel()
	{
		return Plugin.Instance.MyConfig.QuickReset.Value ? "ATH Quick Reset: On" : "ATH Quick Reset: Off";
	}

	/// <summary>Closes the pause menu first, which gives the game its time and its navigator back.</summary>
	private AthController Leave()
	{
		_menu.Close(true);

		return ActiveRun;
	}

	/// <summary>Like <see cref="Leave" />, and the time the menu was open goes back on the clock.</summary>
	private AthController LeaveWithRefund()
	{
		AthController run = Leave();
		Level level = run?.Ctx.CurrentLevel;

		if (level == null || !_clockRan)
		{
			return run;
		}

		level.Refund(DateTime.Now - _openedAt);

		return run;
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

	private void Pause()
	{
		LeaveWithRefund()?.PauseRun();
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

	/// <summary>Flips the setting and keeps the menu open, so the new state can be read off the button.</summary>
	private void FlipQuickReset()
	{
		ConfigEntry<bool> quickReset = Plugin.Instance.MyConfig.QuickReset;

		quickReset.Value = !quickReset.Value;
		ShowQuickReset();
	}
}
