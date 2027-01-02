using Imui.Core;
using Imui.Rendering;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Fades a window in from transparent the first time it is drawn after <see cref="Restart" />, a set delay later, so
///     several windows that appear together come in one after the other. A window that was only away for a while is back at
///     once. The fade scales the alpha of every vertex Imui drew between <see cref="Begin" /> and <see cref="End" />.
/// </summary>
public class UiFadeIn
{
	private const float _seconds = 0.6f;

	private readonly float _delay;

	private float _alpha = 1f;

	/// <summary>Where this frame's drawing started in Imui's vertex buffer.</summary>
	private int _firstVertex;

	private float _since = float.NegativeInfinity;

	/// <summary>The next draw is the first one of a window that just opened.</summary>
	private bool _starts;

	public UiFadeIn(float delay)
	{
		_delay = delay;
	}

	/// <summary>Whether the last draw was already fully faded in.</summary>
	public bool Shown => _alpha >= 1f;

	/// <summary>Makes everything drawn since <paramref name="firstVertex" /> as see-through as <paramref name="alpha" /> says.</summary>
	public static void Fade(ImGui gui, int firstVertex, float alpha)
	{
		if (alpha >= 1f)
		{
			return;
		}

		ImMeshBuffer buffer = gui.MeshBuffer;

		for (int i = firstVertex; i < buffer.VerticesCount; i++)
		{
			buffer.Vertices[i].Color.a = (byte)(buffer.Vertices[i].Color.a * alpha);
		}
	}

	/// <summary>Called right before the window is drawn. Pair it with <see cref="End" />.</summary>
	public void Begin(ImGui gui)
	{
		if (_starts)
		{
			_starts = false;
			_since = Time.unscaledTime;
		}

		_alpha = UiMotion.Ease(Mathf.Clamp01((Time.unscaledTime - _since - _delay) / _seconds));
		_firstVertex = gui.MeshBuffer.VerticesCount;
	}

	public void End(ImGui gui)
	{
		Fade(gui, _firstVertex, _alpha);
	}

	/// <summary>The window opens anew, so its next draw starts the fade.</summary>
	public void Restart()
	{
		_starts = true;
		_alpha = 0f;
	}

	/// <summary>The next draw is fully there at once.</summary>
	public void Settle()
	{
		_starts = false;
		_since = float.NegativeInfinity;
		_alpha = 1f;
	}
}
