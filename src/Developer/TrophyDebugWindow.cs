using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     A window for the mod's author, to move and to size by its corner: one trophy, the numbers behind it live, and a
///     check or a cross for each.
/// </summary>
public class TrophyDebugWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Trophy Debug";

	/// <summary>How big the window is the first time it opens, in rows.</summary>
	private const float _widthRows = 24f;

	private const float _heightRows = 18f;

	/// <summary>How often the numbers are measured, in seconds.</summary>
	private const float _measureSeconds = 0.1f;

	/// <summary>The mark, what is measured, how far it is and what it needs.</summary>
	private static readonly float[] _columns = [0.06f, 0.44f, 0.28f, 0.22f];

	private List<TrophyCheck> _checks = [];

	private float _measuredAt;

	private bool _mouseOver;

	/// <summary>Every trophy there is to earn, by name.</summary>
	public static IReadOnlyList<TrophyKind> Choices { get; } =
		TrophyCatalog.Collectible.OrderBy(kind => kind.Title).ToList();

	public void OnZeepGUI(ImGui gui)
	{
		if (!Developer.ShowTrophyDebug || Plugin.Instance.Services == null)
		{
			return;
		}

		try
		{
			Measure();
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"TrophyDebugWindow: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Developer.ShowTrophyDebug = false;
		}
	}

	private void Measure()
	{
		if (Time.unscaledTime - _measuredAt < _measureSeconds)
		{
			return;
		}

		AthCtx ctx = Plugin.Instance.Services.RunOverlay.ActiveRun?.Ctx;

		_measuredAt = Time.unscaledTime;
		_checks = ctx?.CurrentLevel == null ? [] : TrophyChecks.Of(Developer.DebuggedTrophy, ctx);
	}

	private void Draw(ImGui gui)
	{
		UiTheme.Read(gui);

		ImStyleWindow previous = UiWindow.Translucent(gui);
		bool open = true;
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOver, FirstRect(gui));

		gui.Style.Window = previous;
		Developer.ShowTrophyDebug = open;

		if (!began)
		{
			return;
		}

		try
		{
			DrawContent(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	/// <summary>Where the window opens, in the middle of the right edge. Imui keeps it where it is moved and sized after.</summary>
	private static ImRect FirstRect(ImGui gui)
	{
		ImRect screen = gui.Canvas.SafeScreenRect;
		float width = gui.GetRowHeight() * _widthRows;
		float height = Mathf.Min(gui.GetRowHeight() * _heightRows, screen.H);

		return new ImRect(screen.Right - width - UiMetrics.Margin(gui), screen.Center.y - height * 0.5f, width, height);
	}

	private void DrawContent(ImGui gui)
	{
		Developer.DebuggedTrophy = UiFields.Dropdown(gui, "Trophy", Developer.DebuggedTrophy, Choices, kind => kind.Title, "");
		UiText.Paragraph(gui, Developer.DebuggedTrophy.HowTo, Color.Style.Text.Muted);

		if (_checks.Count == 0)
		{
			UiText.Paragraph(gui, "No hunt is running. The numbers show once a level is raced.", Color.Style.Status.Warning);
			return;
		}

		foreach (TrophyCheck check in _checks)
		{
			DrawCheck(gui, check);
		}
	}

	private static void DrawCheck(ImGui gui, TrophyCheck check)
	{
		ImRect row = UiMetrics.Row(gui, 1f);
		Color32 color = check.Met ? Color.Style.Status.Positive : Color.Style.Status.Bad;

		UiIcons.Draw(gui, UiWidgets.Cell(row, _columns, 0), check.Met ? UiIcon.Check : UiIcon.Cross, color);
		DrawFitted(gui, check.Label, Color.Style.Text.Default, UiWidgets.Cell(row, _columns, 1));
		DrawFitted(gui, check.Value, color, UiWidgets.Cell(row, _columns, 2));
		DrawFitted(gui, check.Needed, Color.Style.Text.Muted, UiWidgets.Cell(row, _columns, 3));
	}

	private static void DrawFitted(ImGui gui, string text, Color32 color, ImRect rect)
	{
		UiText.Draw(gui, text, color, rect, UiText.Fit(gui, text, gui.Style.Layout.TextSize, rect.W), 0f);
	}
}
