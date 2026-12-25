using System;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using UnityEngine;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     Whether the things a hunt depends on are actually there: GTR, Steam, and where
///     the level under the wheels came from.
/// </summary>
public class StatusWindow : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Status";

	private const float _widthFraction = 0.29f;

	private const float _minWidth = 420f;
	private const float _maxWidth = 600f;

	private const string _lobbySource = "Lobby playlist";

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoResizing;

	private float _contentHeight;

	private bool _mouseOverWindow;

	public AthController ActiveRun { get; set; }

	public bool Visible
	{
		get;
		set
		{
			bool wasVisible = field;
			field = value;

			if (value && !wasVisible)
			{
				Plugin.Instance.Services.Health.Refresh();
			}
		}
	}

	public void OnZeepGUI(ImGui gui)
	{
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"StatusWindow: Draw failed, closing it: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
	}

	private void Draw(ImGui gui)
	{
		float width = UiMetrics.Width(gui, _widthFraction, _minWidth, _maxWidth);

		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, Height(gui),
			ImWindowAnchor.BottomLeft);

		bool open = true;

		ImStyleWindow style = UiWindow.Translucent(gui);
		bool began = gui.BeginWindow(_windowTitle, ref open, ref _mouseOverWindow, rect, _windowFlags);

		gui.Style.Window = style;

		if (!began)
		{
			return;
		}

		try
		{
			DrawBackends(gui);
			DrawLevel(gui);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}

		if (!open)
		{
			Visible = false;
		}
	}

	private static void DrawBackends(ImGui gui)
	{
		HealthService health = Plugin.Instance.Services.Health;

		gui.Separator("BACKENDS".AsSpan());
		UiWidgets.BeginLines(gui);
		DrawHealth(gui, health.GraphQl);
		DrawHealth(gui, health.Gtr);
		DrawHealth(gui, health.Steam);
		DrawHealth(gui, health.Zeepkist);
		gui.EndTable();

		if (gui.Button((health.IsChecking ? "Checking..." : "Check again").AsSpan()))
		{
			health.Refresh();
		}

		gui.AddSpacing();
	}

	private static void DrawHealth(ImGui gui, HealthStatus status)
	{
		UiWidgets.Line(gui, status.Name, status.Verdict, DotColour(status));
		gui.Text((status.Detail ?? "").AsSpan(), UiText.Muted(gui), true);
	}

	private static Color32 DotColour(HealthStatus status)
	{
		if (!status.Checked)
		{
			return Color.Style.Text.Muted;
		}

		return status.IsUp ? Color.Style.Status.Good : Color.Style.Status.Danger;
	}

	private void DrawLevel(ImGui gui)
	{
		gui.Separator("CURRENT LEVEL".AsSpan());

		AthController run = ActiveRun;
		Level level = run?.Ctx.CurrentLevel;

		if (level == null)
		{
			gui.Text("No hunt running.".AsSpan(), UiText.Muted(gui));

			return;
		}

		string source = run.RandomLevels.SourceOf(level.LevelUid) ?? _lobbySource;

		UiWidgets.BeginLines(gui);
		UiWidgets.Line(gui, "Source", source, SourceColour(source));
		UiWidgets.Line(gui, "Level", level.Name, Color.Style.Text.LevelName);
		UiWidgets.Line(gui, "Author", level.Author, Color.Style.Text.AuthorName);
		gui.EndTable();
	}

	private static Color32 SourceColour(string source)
	{
		return source == _lobbySource ? Color.Style.Text.Muted : Color.Zeepkist.Medal.AuthorText;
	}

	private float Height(ImGui gui)
	{
		return UiMetrics.WindowHeight(gui, _contentHeight, 14f);
	}
}
