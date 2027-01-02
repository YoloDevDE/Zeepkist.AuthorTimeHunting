using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.Util;
using Imui.Core;
using TMPro;
using UnityEngine;

namespace AuthorTimeHunting.QuickEdit;

/// <summary>Stretches the Stopwatch by an edge or a corner in the HUD Editor. The opposite edge stays where it is.</summary>
public class HudStretch
{
	/// <summary>How near to an edge a press takes hold of it, in pixels.</summary>
	private const float _reach = 14f;

	/// <summary>How big the grips on the edges are, in pixels.</summary>
	private const float _gripSize = 9f;

	/// <summary>The point the game scales the Stopwatch around, when the press came.</summary>
	private Vector2 _anchor;

	/// <summary>The edges across from the ones held.</summary>
	private Vector2 _fixed;

	private Vector2Int _offset;

	private Vector2 _pressedAt;

	private Vector2Int _size;

	private bool _tall;

	private bool _wide;

	public bool Active => _wide || _tall;

	/// <summary>A small square in the middle of each edge, to show that it can be pulled.</summary>
	public static void DrawGrips(ImGui gui, ImRect place)
	{
		DrawGrip(gui, place.X, place.Center.y);
		DrawGrip(gui, place.Right, place.Center.y);
		DrawGrip(gui, place.Center.x, place.Y);
		DrawGrip(gui, place.Center.x, place.Top);
	}

	/// <summary>
	///     The held edge goes where the pointer is. The game scales around a point of its own, so the offsets bring the opposite
	///     edge back to its place.
	/// </summary>
	public void Follow(ImGui gui, Vector2 pointer)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		TMP_Text label = Plugin.Instance.Services.RaceTime.Label;

		if (label == null)
		{
			LetGo();
			return;
		}

		if (_wide)
		{
			config.StopwatchWidth.Value = Stretched(_size.x, _pressedAt.x - _fixed.x, pointer.x - _fixed.x);
		}

		if (_tall)
		{
			config.StopwatchHeight.Value = Stretched(_size.y, _pressedAt.y - _fixed.y, pointer.y - _fixed.y);
		}

		Vector2 grown = new(config.StopwatchWidth.Value / (float)_size.x, config.StopwatchHeight.Value / (float)_size.y);
		Vector2 moved = Vector2.Scale(_fixed - _anchor, Vector2.one - grown);
		Vector2 step = QuickEditPicker.CanvasStep(gui, label.transform, _anchor, _anchor + moved);

		config.StopwatchOffsetX.Value = _offset.x + Mathf.RoundToInt(step.x);
		config.StopwatchOffsetY.Value = _offset.y + Mathf.RoundToInt(step.y);
	}

	public void LetGo()
	{
		_wide = false;
		_tall = false;
	}

	/// <summary>Takes hold of the edge of <paramref name="place" /> at the pointer, or of two at a corner. False away from all of them.</summary>
	public bool Take(ImGui gui, ImRect place, Vector2 pointer)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		TMP_Text label = Plugin.Instance.Services.RaceTime.Label;

		if (label == null)
		{
			return false;
		}

		ImRect anchor = GameRects.OnScreen(gui, label.transform, Vector3.zero, Vector3.zero);

		_anchor = new Vector2(anchor.X, anchor.Y);
		_pressedAt = pointer;
		_fixed = new Vector2(
			pointer.x > place.Center.x ? place.X : place.Right,
			pointer.y > place.Center.y ? place.Y : place.Top
		);
		_wide = pointer.x - place.X <= _reach || place.Right - pointer.x <= _reach;
		_tall = pointer.y - place.Y <= _reach || place.Top - pointer.y <= _reach;
		_size = new Vector2Int(config.StopwatchWidth.Value, config.StopwatchHeight.Value);
		_offset = new Vector2Int(config.StopwatchOffsetX.Value, config.StopwatchOffsetY.Value);

		return Active;
	}

	private static void DrawGrip(ImGui gui, float x, float y)
	{
		gui.Canvas.Rect(new ImRect(x - _gripSize * 0.5f, y - _gripSize * 0.5f, _gripSize, _gripSize), Color.Style.Surface.White);
	}

	/// <summary>
	///     The size in percent once an edge that was <paramref name="before" /> away from the fixed one is <paramref name="now" />
	///     away.
	/// </summary>
	private static int Stretched(int percent, float before, float now)
	{
		return Mathf.RoundToInt(percent * Mathf.Max(0f, now / before));
	}
}
