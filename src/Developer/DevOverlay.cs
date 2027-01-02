using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     The debug numbers Devmode shows in the top left corner: what a frame costs, ATH's heaviest drawer, the
///     profile and the run's state.
/// </summary>
public class DevOverlay : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Dev Overlay";

	private const ImWindowFlag _windowFlags =
		ImWindowFlag.NoTitleBar | ImWindowFlag.NoCloseButton | ImWindowFlag.NoMovingAndResizing;

	/// <summary>How big the text is, as a multiple of the theme's.</summary>
	private const float _textSize = 0.75f;

	/// <summary>How wide the box is, in rows.</summary>
	private const float _widthRows = 26f;

	private const float _opacity = 0.85f;

	private bool _mouseOver;

	public void OnZeepGUI(ImGui gui)
	{
		if (!Developer.ShowDebugInfo || Plugin.Instance.Services == null)
		{
			return;
		}

		UiTheme.Read(gui);

		List<string> lines = Lines();
		float line = gui.GetRowHeight() * _textSize;
		float margin = UiMetrics.Margin(gui);
		ImRect screen = UiScreen.Full(gui);
		float height = line * lines.Count + margin;
		ImRect rect = new(screen.X + margin, screen.Top - margin - height, line * _widthRows, height);
		Color32 back = UiWindow.Back(gui, _opacity);
		ImStyleWindow previous = gui.Style.Window;

		RunBarBand.Bare(gui);

		try
		{
			DrawWindow(gui, rect, lines, back);
		}
		finally
		{
			gui.Style.Window = previous;
		}
	}

	private static void DrawLines(ImGui gui, ImRect rect, List<string> lines, Color32 back)
	{
		float size = gui.Style.Layout.TextSize * _textSize;
		float pad = UiMetrics.Margin(gui) * 0.5f;
		UiColumn rows = new(rect.WithPadding(pad), gui.GetRowHeight() * _textSize);

		gui.Canvas.Rect(rect, back, pad);

		foreach (string text in lines)
		{
			UiText.Draw(gui, text, Color.Style.Text.Default, rows.Row(1f), size, 0f);
		}
	}

	private static List<string> Lines()
	{
		FrameCost cost = Plugin.Instance.Services.FrameCost;
		TimedDrawer heaviest = cost.Drawers.OrderByDescending(drawer => drawer.AverageMs).First();
		float fps = cost.FrameMs > 0f ? 1000f / cost.FrameMs : 0f;
		List<string> lines =
		[
			$"{fps:0} FPS - frame {cost.FrameMs:0.0} ms - ATH {cost.DrawMs:0.00} ms - {cost.CollectionsPerSecond} GC/s",
			$"Heaviest: {heaviest.Name} {heaviest.AverageMs:0.00} ms, peak {heaviest.PeakMs:0.00} ms",
			Developer.FreshProfile ? "Profile: fresh, the dev-profile files" : "Profile: your own",
		];

		lines.AddRange(RunLines(Plugin.Instance.Services.RunOverlay.ActiveRun?.Ctx));

		return lines;
	}

	private static List<string> RunLines(AthCtx ctx)
	{
		if (ctx == null)
		{
			return ["No hunt"];
		}

		Level level = ctx.CurrentLevel;

		return
		[
			$"Level {ctx.Levels.Count} - {level?.LevelUid ?? "-"} - {level?.Status.ToString() ?? "-"}",
			$"Clock {ctx.GetClockTime().TotalSeconds:0} s - free skips {ctx.AvaiableFreeSkips} - paused {ctx.IsPaused}" +
			$" - over {ctx.IsOver}",
			ctx.Cheated ? "Cheated: stays out of the real history" : "No cheats",
		];
	}

	private void DrawWindow(ImGui gui, ImRect rect, List<string> lines, Color32 back)
	{
		bool open = true;

		if (!gui.BeginWindow(_windowTitle, ref open, ref _mouseOver, rect, _windowFlags))
		{
			return;
		}

		try
		{
			DrawLines(gui, rect, lines, back);
		}
		finally
		{
			gui.EndWindow();
		}
	}
}
