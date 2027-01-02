using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.GameUi;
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
///     Picks the HUD window the HUD Editor sets up next: the window under the pointer is framed white, and a press on it
///     picks it and drags it right away, with <see cref="HudMagnets" /> at the screen's edge to drop it on. Drawn before
///     every HUD window, so the click never reaches a button on it.
///     A press on an edge of the Stopwatch stretches it instead, with <see cref="HudStretch" />.
///     The Stopwatch, the attempt over the start lights, the Game Level Name and the Live Ranking are texts of the
///     game, not windows, so their frames are drawn here.
/// </summary>
public class QuickEditPicker : IZeepGUIDrawer
{
	/// <summary>How far a held element has to be pulled before it counts as dragged, in pixels.</summary>
	private const float _dragStart = 6f;

	private readonly HudMagnets _magnets = new();

	private readonly HudStretch _stretch = new();

	/// <summary>Whether the held element was pulled, not only clicked: a click must not drop it on a place.</summary>
	private bool _dragged;

	/// <summary>Where the pointer was last while it holds a HUD element to drag it; null while none is held.</summary>
	private Vector2? _held;

	/// <summary>Where each HUD window was drawn this frame, and where last frame, which the pointer is tested against.</summary>
	private Dictionary<HudTarget, ImRect> _offered = new();

	/// <summary>Where the pointer took hold of the element.</summary>
	private Vector2 _pressedAt;

	/// <summary>What a drag moved the offsets by that did not make a whole pixel yet.</summary>
	private Vector2 _rest;

	private Dictionary<HudTarget, ImRect> _shown = new();

	/// <summary>The HUD window under the pointer while a press can pick it, or null.</summary>
	public HudTarget? Hovered { get; private set; }

	/// <summary>The step in the space <paramref name="transform" /> is placed in, which its offsets move it in.</summary>
	public static Vector2 CanvasStep(ImGui gui, Transform transform, Vector2 from, Vector2 to)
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

	/// <summary>Notes where a HUD window is drawn this frame; one in two parts, like the Hunt Bar's corner, takes both.</summary>
	public void Offer(HudTarget target, ImRect rect)
	{
		if (!_offered.TryGetValue(target, out ImRect known))
		{
			_offered[target] = rect;
			return;
		}

		float left = Mathf.Min(known.X, rect.X);
		float bottom = Mathf.Min(known.Y, rect.Y);

		_offered[target] = new ImRect(
			left,
			bottom,
			Mathf.Max(known.Right, rect.Right) - left,
			Mathf.Max(known.Top, rect.Top) - bottom
		);
	}

	public void OnZeepGUI(ImGui gui)
	{
		HudEditorPanel window = Plugin.Instance.Services.HudPanel;

		(_shown, _offered) = (_offered, _shown);
		_offered.Clear();

		if (!Plugin.Instance.Services.AdjustUi.Visible)
		{
			Hovered = null;
			return;
		}

		Hovered = Plugin.Instance.Services.AdjustUi.Picks ? Under(gui.Input.MousePosition) : null;
		OfferText(gui, Plugin.Instance.Services.RaceTime.Label, HudTarget.Stopwatch);
		ShowGrips(gui, window);
		OfferText(gui, Plugin.Instance.Services.RaceTime.StartLabel, HudTarget.StartBanner);
		OfferText(gui, GameLevelText(), HudTarget.GameLevelName);
		OfferRanking(gui);

		ImMouseEvent click = gui.Input.MouseEvent;
		bool pressed = (click.Type == ImMouseEventType.Down && click.LeftButton) || Input.GetMouseButtonDown(0);

		if (Stretch(gui) || Drag(gui, window) || !pressed)
		{
			return;
		}

		Press(gui, window, Hovered);
	}

	/// <summary>Where the element was drawn last frame, or null while it does not show.</summary>
	public ImRect? PlaceOf(HudTarget target)
	{
		return _shown.TryGetValue(target, out ImRect place) ? place : null;
	}

	/// <summary>Whether the pointer is on the HUD Editor, its toolbar or the Simulate window, whose clicks are their own.</summary>
	private static bool Covered(Vector2 pointer)
	{
		ModServices services = Plugin.Instance.Services;

		return services.AdjustUi.Covers(pointer) || services.HudSimulate.Covers(pointer) || services.HudToolbar.Covers(pointer);
	}

	/// <summary>One frame around all rows of the game's live ranking, while it shows.</summary>
	private static void OfferRanking(ImGui gui)
	{
		List<ImRect> rows = LiveRankingMedals.ShownRows()
			.Select(row => GameRects.OnScreen(gui, row, row.rect.min, row.rect.max))
			.Where(rect => rect.W > 0f && rect.H > 0f)
			.ToList();

		if (rows.Count == 0)
		{
			return;
		}

		float left = rows.Min(rect => rect.X);
		float bottom = rows.Min(rect => rect.Y);
		ImRect board = new(left, bottom, rows.Max(rect => rect.Right) - left, rows.Max(rect => rect.Top) - bottom);

		QuickEditFrame.Draw(gui, board, default, HudTarget.LiveRanking);
	}

	/// <summary>The frame around a text of the game, where it draws its letters, while it shows.</summary>
	private static void OfferText(ImGui gui, TMP_Text label, HudTarget target)
	{
		if (label == null || !label.isActiveAndEnabled)
		{
			return;
		}

		ImRect rect = GameRects.OnScreen(gui, label.transform, label.textBounds.min, label.textBounds.max);

		if (rect.W <= 0f || rect.H <= 0f)
		{
			return;
		}

		QuickEditFrame.Draw(gui, rect, default, target);
	}

	/// <summary>The press picks the element unless it is picked already, and goes no further.</summary>
	private static void PickOnPress(ImGui gui, HudEditorPanel window, HudTarget target)
	{
		gui.Input.UseMouseEvent();

		if (window.Edits(target))
		{
			return;
		}

		window.Pick(target);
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

	/// <summary>
	///     Drags the held HUD element by its offsets while the left button stays down; true while it does, so nothing
	///     else takes the pointer. The offsets' range in the settings stops it. Let go close to a place, it takes that.
	/// </summary>
	private bool Drag(ImGui gui, HudEditorPanel window)
	{
		if (_held == null)
		{
			return false;
		}

		if (!window.Moves || !Input.GetMouseButton(0))
		{
			LetGo(window);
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
		ShowPlaces(gui, window.Target, pointer);

		return true;
	}

	/// <summary>The button was let go. An element that cannot be moved anymore is dropped nowhere.</summary>
	private void LetGo(HudEditorPanel window)
	{
		_held = null;

		if (window.Moves && HudWindowEditor.HasPlaces(window.Target))
		{
			_magnets.Drop(HudWindowEditor.Window(window.Target));
		}

		_magnets.Forget();
	}

	/// <summary>
	///     A press on a HUD element picks it, unless it is picked already, and the same press holds it, so it follows the
	///     pointer at once.
	/// </summary>
	private void Press(ImGui gui, HudEditorPanel window, HudTarget? target)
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

		if (target.Value == HudTarget.Stopwatch && TakeEdge(gui))
		{
			return;
		}

		_held = gui.Input.MousePosition;
		_pressedAt = gui.Input.MousePosition;
		_dragged = false;
		_rest = Vector2.zero;
		gui.Input.UseMouseEvent();
	}

	/// <summary>The Stopwatch's grips, while it is the picked element.</summary>
	private void ShowGrips(ImGui gui, HudEditorPanel window)
	{
		if (!window.Edits(HudTarget.Stopwatch) || !_offered.TryGetValue(HudTarget.Stopwatch, out ImRect place))
		{
			return;
		}

		HudStretch.DrawGrips(gui, place);
	}

	/// <summary>The places to drop the element on, once it was pulled and if it has any.</summary>
	private void ShowPlaces(ImGui gui, HudTarget target, Vector2 pointer)
	{
		_dragged = _dragged || Vector2.Distance(pointer, _pressedAt) >= _dragStart;

		if (!_dragged || !HudWindowEditor.HasPlaces(target) || PlaceOf(target) == null)
		{
			return;
		}

		_magnets.Follow(gui, PlaceOf(target).Value);
	}

	/// <summary>Stretches the Stopwatch by the edge held while the left button stays down; true while it does.</summary>
	private bool Stretch(ImGui gui)
	{
		if (!_stretch.Active)
		{
			return false;
		}

		if (!Input.GetMouseButton(0))
		{
			_stretch.LetGo();
			return false;
		}

		_stretch.Follow(gui, gui.Input.MousePosition);

		return true;
	}

	/// <summary>Whether the press took hold of an edge of the Stopwatch, which stretches it from there.</summary>
	private bool TakeEdge(ImGui gui)
	{
		ImRect? place = PlaceOf(HudTarget.Stopwatch);

		return place != null && _stretch.Take(gui, place.Value, gui.Input.MousePosition);
	}

	/// <summary>
	///     The HUD element under the pointer, or none. ATH's lie over the game's, and among them the one drawn last lies on top,
	///     which is the Hunt Bar.
	/// </summary>
	private HudTarget? Under(Vector2 pointer)
	{
		if (Covered(pointer))
		{
			return null;
		}

		return _shown.Where(shown => shown.Value.Contains(pointer))
			.Select(shown => (HudTarget?)shown.Key)
			.OrderBy(target => HudWindowEditor.IsGames(target.Value))
			.ThenByDescending(target => target == HudTarget.RunBar)
			.ThenByDescending(target => target)
			.FirstOrDefault();
	}
}
