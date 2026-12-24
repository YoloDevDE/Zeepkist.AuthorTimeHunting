using Imui.Controls;
using Imui.Core;
using Imui.Rendering;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Slides what is drawn between <see cref="Begin" /> and <see cref="End" /> in from the right and fades it in,
///     each time <see cref="Restart" /> is called. It moves the vertices Imui drew, the way <see cref="UiFadeIn" />
///     fades them, so the widgets are hit where they end up.
/// </summary>
public class UiSlideIn
{
	private const float _seconds = 0.2f;

	/// <summary>How far to the right the drawing starts, in rows.</summary>
	private const float _rows = 1.5f;

	/// <summary>Where this frame's drawing started in Imui's vertex buffer.</summary>
	private int _firstVertex;

	private float _progress = 1f;

	private float _since = float.NegativeInfinity;

	public void Restart()
	{
		_since = Time.unscaledTime;
	}

	/// <summary>Called right before the drawing. Pair it with <see cref="End" />.</summary>
	public void Begin(ImGui gui)
	{
		_progress = UiMotion.Ease(Mathf.Clamp01((Time.unscaledTime - _since) / _seconds));
		_firstVertex = gui.MeshBuffer.VerticesCount;
	}

	public void End(ImGui gui)
	{
		if (_progress >= 1f)
		{
			return;
		}

		ImMeshBuffer buffer = gui.MeshBuffer;
		float offset = gui.GetRowHeight() * _rows * (1f - _progress);

		for (int i = _firstVertex; i < buffer.VerticesCount; i++)
		{
			buffer.Vertices[i].Position.x += offset;
			buffer.Vertices[i].Color.a = (byte)(buffer.Vertices[i].Color.a * _progress);
		}
	}
}
