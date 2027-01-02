using System;
using Imui.Core;
using Imui.Rendering;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Two pages side by side, one pushing the other out sideways like on a tablet. It moves the vertices Imui drew, the way
///     <see cref="UiSlideIn" /> does, so the caller clips them to the page.
/// </summary>
public class UiPagePush
{
	private const float _seconds = 0.3f;

	private float _since = float.NegativeInfinity;

	/// <summary>Whether the right page comes in. Else the left one comes back.</summary>
	private bool _toRight;

	public bool Running => Time.unscaledTime - _since < _seconds;

	/// <summary>How far the pages have moved: 0 shows the left one, 1 the right one.</summary>
	private float Moved
	{
		get
		{
			float progress = UiMotion.Ease(Mathf.Clamp01((Time.unscaledTime - _since) / _seconds));

			return _toRight ? progress : 1f - progress;
		}
	}

	/// <summary>Draws both pages, each <paramref name="width" /> wide, where they are right now.</summary>
	public void Draw(ImGui gui, float width, Action left, Action right)
	{
		float moved = Moved;

		DrawShifted(gui, left, -moved * width);
		DrawShifted(gui, right, (1f - moved) * width);
	}

	public void Start(bool toRight)
	{
		_toRight = toRight;
		_since = Time.unscaledTime;
	}

	public void Stop()
	{
		_since = float.NegativeInfinity;
	}

	private static void DrawShifted(ImGui gui, Action page, float offset)
	{
		ImMeshBuffer buffer = gui.MeshBuffer;
		int firstVertex = buffer.VerticesCount;
		int firstMesh = buffer.MeshesCount - 1;
		Rect clip = buffer.Meshes[firstMesh].ClipRect.Rect;

		page();

		for (int i = firstVertex; i < buffer.VerticesCount; i++)
		{
			buffer.Vertices[i].Position.x += offset;
		}

		ShiftClips(buffer, firstMesh, clip, offset);
	}

	/// <summary>A list in the page clips its own rows: that moves along, but never out of the caller's clip.</summary>
	private static void ShiftClips(ImMeshBuffer buffer, int firstMesh, Rect clip, float offset)
	{
		for (int i = firstMesh; i < buffer.MeshesCount; i++)
		{
			Rect own = buffer.Meshes[i].ClipRect.Rect;

			if (own == clip)
			{
				continue;
			}

			float left = Mathf.Clamp(own.xMin + offset, clip.xMin, clip.xMax);
			float right = Mathf.Clamp(own.xMax + offset, clip.xMin, clip.xMax);

			buffer.Meshes[i].ClipRect.Rect = Rect.MinMaxRect(left, own.yMin, right, own.yMax);
		}
	}
}
