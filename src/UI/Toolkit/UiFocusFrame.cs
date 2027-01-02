using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Shows where the controller is: four corners around the focused widget that glide to the next one, breathe while
///     they wait and close in on a press. White on a dark edge, so they stand out on every color.
/// </summary>
public static class UiFocusFrame
{
	private const float _glideSeconds = 0.12f;

	private const float _pressSeconds = 0.06f;

	/// <summary>How long one breath out and in takes, in seconds.</summary>
	private const float _breathSeconds = 1.4f;

	/// <summary>Sizes in rows: the room to the widget, how far a breath goes, and the strokes.</summary>
	private const float _gapRows = 0.14f;

	private const float _breathRows = 0.06f;

	private const float _strokeRows = 0.1f;

	private const float _edgeRows = 0.05f;

	/// <summary>How long a corner's arms are: a share of the widget's shorter side, up to this many rows.</summary>
	private const float _armShare = 0.35f;

	private const float _armRows = 0.8f;

	private static readonly Color32 _edgeColour = new(0, 0, 0, 200);

	private static uint _id;

	/// <summary>Where the glide on now started, and when.</summary>
	private static ImRect _from;

	private static float _since;

	/// <summary>Where the frame was drawn last, and in which frame of the game.</summary>
	private static ImRect _shown;

	private static int _shownFrame;

	/// <summary>How far the corners have closed in for a press, from 0 to 1.</summary>
	private static float _pressed;

	/// <summary>Draws the frame around the focused widget. <paramref name="colour" /> is what the corners are drawn in.</summary>
	public static void Draw(ImGui gui, uint id, ImRect rect, Color32 colour, bool pressed)
	{
		Follow(id, rect);

		float row = gui.GetRowHeight();
		float breath = Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / _breathSeconds) * _breathRows;

		_pressed = Mathf.MoveTowards(_pressed, pressed ? 1f : 0f, Time.unscaledDeltaTime / _pressSeconds);

		float gap = row * (_gapRows + breath) * (1f - _pressed);
		ImRect frame = new(_shown.X - gap, _shown.Y - gap, _shown.W + gap * 2f, _shown.H + gap * 2f);
		float arm = Mathf.Min(Mathf.Min(frame.W, frame.H) * _armShare, row * _armRows);
		float stroke = row * _strokeRows;

		DrawCorners(gui, frame, arm, _edgeColour, stroke, row * _edgeRows);
		DrawCorners(gui, frame, arm, colour, stroke, 0f);
	}

	/// <summary>One corner: an arm along and one up, both leading <paramref name="inward" />, grown by the edge on every side.</summary>
	private static void DrawCorner(ImGui gui, Vector2 corner, Vector2 inward, float arm, Color32 colour, float stroke, float edge)
	{
		float thick = stroke + edge * 2f;
		float length = arm + edge * 2f;
		Vector2 start = corner - inward * (stroke * 0.5f + edge);

		gui.Canvas.Rect(Span(start, new Vector2(inward.x * length, inward.y * thick)), colour);
		gui.Canvas.Rect(
			Span(start + new Vector2(0f, inward.y * thick), new Vector2(inward.x * thick, inward.y * (length - thick))),
			colour
		);
	}

	private static void DrawCorners(ImGui gui, ImRect frame, float arm, Color32 colour, float stroke, float edge)
	{
		DrawCorner(gui, new Vector2(frame.X, frame.Y), new Vector2(1f, 1f), arm, colour, stroke, edge);
		DrawCorner(gui, new Vector2(frame.Right, frame.Y), new Vector2(-1f, 1f), arm, colour, stroke, edge);
		DrawCorner(gui, new Vector2(frame.X, frame.Top), new Vector2(1f, -1f), arm, colour, stroke, edge);
		DrawCorner(gui, new Vector2(frame.Right, frame.Top), new Vector2(-1f, -1f), arm, colour, stroke, edge);
	}

	/// <summary>Moves the frame toward the widget. After a pause, such as a menu just opened, it is there at once.</summary>
	private static void Follow(uint id, ImRect rect)
	{
		bool fresh = Time.frameCount - _shownFrame > 1;

		if (fresh || id != _id)
		{
			_id = id;
			_from = fresh ? rect : _shown;
			_since = Time.unscaledTime;
		}

		float progress = UiMotion.Ease(Mathf.Clamp01((Time.unscaledTime - _since) / _glideSeconds));

		_shown = new ImRect(
			Mathf.Lerp(_from.X, rect.X, progress),
			Mathf.Lerp(_from.Y, rect.Y, progress),
			Mathf.Lerp(_from.W, rect.W, progress),
			Mathf.Lerp(_from.H, rect.H, progress)
		);
		_shownFrame = Time.frameCount;
	}

	/// <summary>The rect from one point to another, whichever way the size leads.</summary>
	private static ImRect Span(Vector2 start, Vector2 size)
	{
		return new ImRect(
			Mathf.Min(start.x, start.x + size.x),
			Mathf.Min(start.y, start.y + size.y),
			Mathf.Abs(size.x),
			Mathf.Abs(size.y)
		);
	}
}
