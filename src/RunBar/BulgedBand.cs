using System.Collections.Generic;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>The outline of the Vertical layout's band and the bulge around its clock as one shape, with no line between them.</summary>
public class BulgedBand
{
	/// <summary>How many lines a rounded corner is made of.</summary>
	private const int _cornerSteps = 6;

	/// <summary>How round the two inner corners are, where the bulge leaves the band, as a share of the outer ones.</summary>
	private const float _innerShare = 0.25f;

	private readonly ImRect _body;

	private readonly ImRect _bulge;

	private readonly bool _left;

	private readonly float _radius;

	/// <summary>With <paramref name="left" /> the band stands at the left of the screen and bulges to the right.</summary>
	public BulgedBand(ImRect body, ImRect bulge, bool left, float radius)
	{
		_body = body;
		_bulge = bulge;
		_left = left;
		_radius = radius;
	}

	/// <summary>The room both take together.</summary>
	public ImRect Bounds => new(Mathf.Min(_body.X, _bulge.X), _body.Y, _body.W + _bulge.W, _body.H);

	/// <summary>Draws the outline inward, <paramref name="inset" /> inside the edge.</summary>
	public void Outline(ImGui gui, float inset, float thickness, Color32 colour)
	{
		gui.Canvas.Line(Path(inset), colour, true, thickness, 0f);
	}

	/// <summary>The corners counterclockwise, as Imui draws an outline inward. Laid out bulging left, mirrored for the other side.</summary>
	private Vector2[] Path(float inset)
	{
		float outer = Mathf.Max(1f, _radius - inset);
		float inner = _radius * _innerShare + inset;
		float left = _body.X + inset;
		float right = _body.Right - inset;
		float bottom = _body.Y + inset;
		float top = _body.Top - inset;
		float far = _body.X - _bulge.W + inset;
		float low = _bulge.Y + inset;
		float high = _bulge.Top - inset;
		List<Vector2> path = [];

		Corner(path, new Vector2(left + outer, bottom + outer), outer, 180f, 90f);
		Corner(path, new Vector2(right - outer, bottom + outer), outer, 270f, 90f);
		Corner(path, new Vector2(right - outer, top - outer), outer, 0f, 90f);
		Corner(path, new Vector2(left + outer, top - outer), outer, 90f, 90f);
		Corner(path, new Vector2(left - inner, high + inner), inner, 0f, -90f);
		Corner(path, new Vector2(far + outer, high - outer), outer, 90f, 90f);
		Corner(path, new Vector2(far + outer, low + outer), outer, 180f, 90f);
		Corner(path, new Vector2(left - inner, low - inner), inner, 90f, -90f);

		if (_left)
		{
			Mirror(path);
		}

		return path.ToArray();
	}

	private static void Corner(List<Vector2> path, Vector2 center, float radius, float from, float sweep)
	{
		for (int step = 0; step <= _cornerSteps; step++)
		{
			float angle = (from + sweep * step / _cornerSteps) * Mathf.Deg2Rad;

			path.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
		}
	}

	private void Mirror(List<Vector2> path)
	{
		for (int i = 0; i < path.Count; i++)
		{
			path[i] = new Vector2(_body.Center.x * 2f - path[i].x, path[i].y);
		}

		path.Reverse();
	}
}
