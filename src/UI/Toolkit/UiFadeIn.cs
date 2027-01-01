using Imui.Core;
using Imui.Rendering;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Fades a window in from transparent whenever it appears after not being drawn, a set delay after it appears,
///     so several windows that appear together come in one after the other. Imui can only darken what it draws, so
///     the fade scales the alpha of every vertex drawn between <see cref="Begin" /> and <see cref="End" />.
/// </summary>
public class UiFadeIn
{
	private const float _seconds = 0.6f;

	private readonly float _delay;

	private float _alpha;

	/// <summary>Where this frame's drawing started in Imui's vertex buffer.</summary>
	private int _firstVertex;

	private int _lastFrame = -1;

	private float _since;

	public UiFadeIn(float delay)
	{
		_delay = delay;
	}

	/// <summary>Whether the last draw was already fully faded in.</summary>
	public bool Shown => _alpha >= 1f;

	/// <summary>Called right before the window is drawn. Pair it with <see cref="End" />.</summary>
	public void Begin(ImGui gui)
	{
		if (_lastFrame < Time.frameCount - 1)
		{
			_since = Time.unscaledTime;
		}

		_lastFrame = Time.frameCount;
		_alpha = UiMotion.Ease(Mathf.Clamp01((Time.unscaledTime - _since - _delay) / _seconds));
		_firstVertex = gui.MeshBuffer.VerticesCount;
	}

	/// <summary>The next draw is fully there at once, also of a window that was away.</summary>
	public void Settle()
	{
		_since = float.NegativeInfinity;
		_lastFrame = Time.frameCount;
	}

	public void End(ImGui gui)
	{
		if (_alpha >= 1f)
		{
			return;
		}

		ImMeshBuffer buffer = gui.MeshBuffer;

		for (int i = _firstVertex; i < buffer.VerticesCount; i++)
		{
			buffer.Vertices[i].Color.a = (byte)(buffer.Vertices[i].Color.a * _alpha);
		}
	}
}
