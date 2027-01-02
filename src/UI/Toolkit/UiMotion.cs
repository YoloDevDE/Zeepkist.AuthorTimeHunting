using System.Collections.Generic;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     How far a control is into being hovered, and into being held: 0 for neither, 1 for all the way there, and
///     the frames in between.
/// </summary>
public static class UiMotion
{
	private const float _hoverSeconds = 0.12f;

	private const float _pressSeconds = 0.08f;

	/// <summary>How long one tile of a wave hops, and how much later the next one starts, in seconds.</summary>
	private const float _waveSeconds = 0.45f;

	private const float _waveStep = 0.08f;

	private static readonly Dictionary<uint, float> _values = new();

	private static readonly Dictionary<uint, int> _seen = new();

	private static readonly List<uint> _stale = [];

	private static int _frame = -1;

	/// <summary>Smoothstep: the ends are soft, so nothing starts or stops with a jolt.</summary>
	public static float Ease(float t)
	{
		return t * t * (3f - 2f * t);
	}

	public static float Hover(uint id, bool hovered)
	{
		return Ease(Toward(id * 2, hovered, _hoverSeconds));
	}

	public static float Press(uint id, bool held)
	{
		return Ease(Toward(id * 2 + 1, held, _pressSeconds));
	}

	/// <summary>A hop that runs along a row of tiles from <paramref name="since" /> on: from 0 up to 1 and back.</summary>
	public static float Wave(float since, int index)
	{
		float progress = Mathf.Clamp01((Time.unscaledTime - since - index * _waveStep) / _waveSeconds);

		return Mathf.Sin(progress * Mathf.PI);
	}

	private static void Collect()
	{
		foreach (KeyValuePair<uint, int> entry in _seen)
		{
			if (entry.Value >= _frame - 1)
			{
				continue;
			}

			_stale.Add(entry.Key);
		}
	}

	private static void Forget()
	{
		foreach (uint key in _stale)
		{
			_values.Remove(key);
			_seen.Remove(key);
		}
	}

	/// <summary>Forgets whatever was not drawn last frame.</summary>
	private static void Prune()
	{
		if (_frame == Time.frameCount)
		{
			return;
		}

		_frame = Time.frameCount;
		_stale.Clear();

		Collect();
		Forget();
	}

	private static float Toward(uint key, bool active, float seconds)
	{
		Prune();

		_values.TryGetValue(key, out float current);

		float step = Time.unscaledDeltaTime / seconds;
		float next = Mathf.Clamp01(current + (active ? step : -step));

		_values[key] = next;
		_seen[key] = Time.frameCount;

		return next;
	}
}
