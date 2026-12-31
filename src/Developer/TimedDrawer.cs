using System.Diagnostics;
using AuthorTimeHunting.Patches;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     A drawer wrapped so it draws in ATH's theme and font and the time its drawing takes can be read: on average, and at its
///     worst lately. It draws nothing while the game's Tab leaderboard is up, so that is not covered, and while ATH's UI is hidden.
/// </summary>
public class TimedDrawer : IZeepGUIDrawer
{
	/// <summary>How much of each new frame goes into the average. Small, so the number settles instead of flickering.</summary>
	private const float _smoothing = 0.05f;

	/// <summary>How long the worst frame is held before a new one is looked for.</summary>
	private const float _peakSeconds = 1f;

	private readonly IZeepGUIDrawer _inner;

	private readonly Stopwatch _stopwatch = new();

	private float _peak;

	private float _peakSince;

	public TimedDrawer(IZeepGUIDrawer inner)
	{
		_inner = inner;
		Name = inner.GetType().Name;
	}

	public string Name { get; }

	public float AverageMs { get; private set; }

	public float PeakMs { get; private set; }

	public void OnZeepGUI(ImGui gui)
	{
		if (OnlineTabLeaderboardOpenPatch.Showing || UiSwitch.Hidden)
		{
			return;
		}

		_stopwatch.Restart();

		ImStyleSheet previous = HudTheme.Push(gui);

		UiFont.Push(gui);

		try
		{
			_inner.OnZeepGUI(gui);
		}
		finally
		{
			UiFont.Pop(gui);
			HudTheme.Pop(gui, previous);
			Record((float)_stopwatch.Elapsed.TotalMilliseconds);
		}
	}

	private void Record(float milliseconds)
	{
		AverageMs += (milliseconds - AverageMs) * _smoothing;
		_peak = Mathf.Max(_peak, milliseconds);

		if (Time.unscaledTime - _peakSince < _peakSeconds)
		{
			return;
		}

		PeakMs = _peak;
		_peak = 0f;
		_peakSince = Time.unscaledTime;
	}
}
