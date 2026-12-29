using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Ranking;
using AuthorTimeHunting.Service;
using BepInEx.Configuration;
using Imui.Core;
using Imui.IO.Events;
using TMPro;
using UnityEngine;
using ZeepSDK.UI;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>
///     Picks the HUD window Quick Edit sets up next: while it is choosing, the window under the pointer is framed
///     white, and a press on it picks it and drags it right away. Drawn before every HUD window,
///     so the click never reaches a button on it.
///     The Stopwatch, the attempt over the start lights, the Game Level Name and the Live Ranking are texts of the
///     game, not windows, so their frames are drawn here.
/// </summary>
public class QuickEditPicker : IZeepGUIDrawer
{
	/// <summary>Where the pointer was last while it holds a HUD element to drag it; null while none is held.</summary>
	private Vector2? _held;

	/// <summary>Where each HUD window was drawn this frame, and where last frame, which the pointer is tested against.</summary>
	private Dictionary<HudTarget, ImRect> _offered = new();

	/// <summary>What a drag moved the offsets by that did not make a whole pixel yet.</summary>
	private Vector2 _rest;

	private Dictionary<HudTarget, ImRect> _shown = new();

	/// <summary>The HUD window under the pointer while choosing, or null.</summary>
	public HudTarget? Hovered { get; private set; }

	public void OnZeepGUI(ImGui gui)
	{
		QuickEditWindow window = Plugin.Instance.Services.QuickEdit;

		(_shown, _offered) = (_offered, _shown);
		_offered.Clear();
		Hovered = window.Choosing ? Under(gui.Input.MousePosition) : null;
		OfferText(gui, Plugin.Instance.Services.RaceTime.Label, HudTarget.Stopwatch);
		OfferText(gui, Plugin.Instance.Services.RaceTime.StartLabel, HudTarget.StartBanner);
		OfferText(gui, GameLevelText(), HudTarget.GameLevelName);
		OfferRanking(gui);

		ImMouseEvent click = gui.Input.MouseEvent;
		bool pressed = (click.Type == ImMouseEventType.Down && click.LeftButton) || Input.GetMouseButtonDown(0);

		if (Drag(gui, window) || !pressed)
		{
			return;
		}

		Press(gui, window, Under(gui.Input.MousePosition));
	}

	/// <summary>Notes where a HUD window is drawn this frame; one in two parts, like the Run Bar's corner, takes both.</summary>
	public void Offer(HudTarget target, ImRect rect)
	{
		if (!_offered.TryGetValue(target, out ImRect known))
		{
			_offered[target] = rect;
			return;
		}

		float left = Mathf.Min(known.X, rect.X);
		float bottom = Mathf.Min(known.Y, rect.Y);

		_offered[target] = new ImRect(left, bottom, Mathf.Max(known.Right, rect.Right) - left,
			Mathf.Max(known.Top, rect.Top) - bottom);
	}

	/// <summary>The game's line with the level's name over its leaderboard, or null outside a level.</summary>
	public static TMP_Text GameLevelText()
	{
		PlayerManager manager = PlayerManager.Instance;

		if (manager == null || manager.currentMaster == null || manager.currentMaster.OnlineGameplayUI == null)
		{
			return null;
		}

		return manager.currentMaster.OnlineGameplayUI.GameLevelText;
	}

	/// <summary>The frame around a text of the game, where it draws its letters, while it shows.</summary>
	private static void OfferText(ImGui gui, TMP_Text label, HudTarget target)
	{
		if (label == null || !label.isActiveAndEnabled)
		{
			return;
		}

		ImRect rect = OnScreen(gui, label.transform, label.textBounds.min, label.textBounds.max);

		if (rect.W <= 0f || rect.H <= 0f)
		{
			return;
		}

		QuickEditFrame.Draw(gui, rect, default, target);
	}

	/// <summary>One frame around all rows of the game's live ranking, while it shows.</summary>
	private static void OfferRanking(ImGui gui)
	{
		List<ImRect> rows = LiveRankingMedals.ShownRows().Select(row => OnScreen(gui, row, row.rect.min, row.rect.max))
			.Where(rect => rect.W > 0f && rect.H > 0f).ToList();

		if (rows.Count == 0)
		{
			return;
		}

		float left = rows.Min(rect => rect.X);
		float bottom = rows.Min(rect => rect.Y);
		ImRect board = new(left, bottom, rows.Max(rect => rect.Right) - left, rows.Max(rect => rect.Top) - bottom);

		QuickEditFrame.Draw(gui, board, default, HudTarget.LiveRanking);
	}

	/// <summary>
	///     Where the box from <paramref name="min" /> to <paramref name="max" />, in the local space of a part of the
	///     game's own UI, stands among ATH's windows; empty outside a canvas.
	/// </summary>
	private static ImRect OnScreen(ImGui gui, Transform transform, Vector3 min, Vector3 max)
	{
		Canvas canvas = transform.GetComponentInParent<Canvas>();

		if (canvas == null)
		{
			return default;
		}

		Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
		Vector2 low = RectTransformUtility.WorldToScreenPoint(camera, transform.TransformPoint(min));
		Vector2 high = RectTransformUtility.WorldToScreenPoint(camera, transform.TransformPoint(max));
		float scale = gui.Canvas.ScreenScale;

		return new ImRect(low.x / scale, low.y / scale, (high.x - low.x) / scale, (high.y - low.y) / scale);
	}

	/// <summary>
	///     A press on a HUD element: while choosing it picks it, unless it is picked already, and the same press holds
	///     it, so it follows the pointer at once.
	/// </summary>
	private void Press(ImGui gui, QuickEditWindow window, HudTarget? target)
	{
		if (target == null)
		{
			return;
		}

		PickOnPress(gui, window, target.Value);

		if (!window.Moves || window.Target != target.Value)
		{
			return;
		}

		_held = gui.Input.MousePosition;
		_rest = Vector2.zero;
		gui.Input.UseMouseEvent();
	}

	/// <summary>While choosing, the press picks the element unless it is picked already, and goes no further.</summary>
	private static void PickOnPress(ImGui gui, QuickEditWindow window, HudTarget target)
	{
		if (!window.Choosing)
		{
			return;
		}

		gui.Input.UseMouseEvent();

		if (window.Edits(target))
		{
			return;
		}

		window.Pick(target);
	}

	/// <summary>
	///     Drags the held HUD element by its offsets while the left button stays down; true while it does, so nothing
	///     else takes the pointer. The offsets' range in the settings stops it.
	/// </summary>
	private bool Drag(ImGui gui, QuickEditWindow window)
	{
		if (_held == null)
		{
			return false;
		}

		if (!window.Moves || !Input.GetMouseButton(0))
		{
			_held = null;
			return false;
		}

		Vector2 pointer = gui.Input.MousePosition;
		Vector2 step = Step(gui, window.Target, _held.Value, pointer) + _rest;
		int x = Mathf.RoundToInt(step.x);
		int y = Mathf.RoundToInt(step.y);
		(ConfigEntry<int> offsetX, ConfigEntry<int> offsetY) = HudWindowEditor.Offsets(window.Target);

		offsetX.Value += x;
		offsetY.Value += y;
		_rest = step - new Vector2(x, y);
		_held = pointer;

		return true;
	}

	/// <summary>
	///     How far the pointer going <paramref name="from" /> <paramref name="to" /> moves the offsets, more X right
	///     and more Y down: the HUD windows' are in ATH's pixels, the Stopwatch's in those of the game's canvas.
	/// </summary>
	private static Vector2 Step(ImGui gui, HudTarget target, Vector2 from, Vector2 to)
	{
		TMP_Text label = Plugin.Instance.Services.RaceTime.Label;

		if (target != HudTarget.Stopwatch || label == null)
		{
			return new Vector2(to.x - from.x, from.y - to.y);
		}

		return CanvasStep(gui, label.transform, from, to);
	}

	/// <summary>The step in the space <paramref name="transform" /> is placed in, which its offsets move it in.</summary>
	private static Vector2 CanvasStep(ImGui gui, Transform transform, Vector2 from, Vector2 to)
	{
		RectTransform parent = transform.parent as RectTransform;
		Canvas canvas = transform.GetComponentInParent<Canvas>();

		if (parent == null || canvas == null)
		{
			return new Vector2(to.x - from.x, from.y - to.y);
		}

		Camera camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
		float scale = gui.Canvas.ScreenScale;

		RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, from * scale, camera, out Vector2 start);
		RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, to * scale, camera, out Vector2 end);

		return new Vector2(end.x - start.x, start.y - end.y);
	}

	/// <summary>The HUD window under the pointer, or none.</summary>
	private HudTarget? Under(Vector2 pointer)
	{
		if (Covered(pointer))
		{
			return null;
		}

		return _shown.Where(shown => shown.Value.Contains(pointer)).Select(shown => (HudTarget?)shown.Key)
			.FirstOrDefault();
	}

	/// <summary>Whether the pointer is on the HUD Editor or the Simulate window, whose clicks are their own.</summary>
	private static bool Covered(Vector2 pointer)
	{
		ModServices services = Plugin.Instance.Services;

		return services.AdjustUi.Covers(pointer) || services.HudSimulate.Covers(pointer);
	}
}
