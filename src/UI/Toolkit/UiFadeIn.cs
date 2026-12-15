using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Fades a window in whenever it appears after not being drawn, a set delay after it appears, so several
///     windows that appear together come in one after the other.
/// </summary>
public class UiFadeIn
{
	private const float _seconds = 0.6f;

	private readonly float _delay;

	private int _lastFrame = -1;

	private float _since;

	public UiFadeIn(float delay)
	{
		_delay = delay;
	}

	/// <summary>Called right before the window is drawn. Pair it with <see cref="End" />.</summary>
	public void Begin(ImGui gui)
	{
		if (_lastFrame < Time.frameCount - 1)
		{
			_since = Time.unscaledTime;
		}

		_lastFrame = Time.frameCount;

		float alpha = Mathf.Clamp01((Time.unscaledTime - _since - _delay) / _seconds);

		gui.Canvas.PushInvColorMul(1f - UiMotion.Ease(alpha));
	}

	public void End(ImGui gui)
	{
		gui.Canvas.PopInvColorMul();
	}
}
