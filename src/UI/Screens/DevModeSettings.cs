using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Devmode part of the Developer settings, only for the mod's author: its switch, and while it is on the
///     debug options - every trophy for a moment, the debug numbers, cheats for the run, and a fresh profile.
/// </summary>
public static class DevModeSettings
{
	private const int _cheatMinutesMs = 5 * 60 * 1000;

	private const float _headingRows = 0.85f;

	private const string _devModeHint = "Debug options for the mod's author. Nothing here is meant as progress: what "
	                                    + "it shows lasts until the game restarts, and a run a cheat touched stays out "
	                                    + "of the real history.";

	private const string _allTrophiesHint = "Every trophy shows as earned, to look at or share. Nothing is saved: it "
	                                        + "lasts until the game restarts or Devmode is off.";

	private const string _debugInfoHint = "What a frame costs, ATH's heaviest drawer, the profile and the run's state, "
	                                      + "in the top left corner.";

	public static void Draw(ImGui gui)
	{
		if (!Developer.IsAuthor)
		{
			return;
		}

		Heading(gui, "DEVMODE");

		bool on = UiFields.Toggle(gui, "Devmode", Developer.On, _devModeHint);

		if (on != Developer.On)
		{
			Developer.SetDevMode(on);
		}

		if (!Developer.On)
		{
			return;
		}

		Developer.ShowAllTrophies = UiFields.Toggle(gui, "Show All Trophies", Developer.ShowAllTrophies,
			_allTrophiesHint);
		Developer.ShowDebugInfo = UiFields.Toggle(gui, "Show Debug Info", Developer.ShowDebugInfo, _debugInfoHint);
		DrawRunCheats(gui);
		DrawProfile(gui);
	}

	/// <summary>Time on or off the clock and a free skip, while a run is on. The run then stays out of the history.</summary>
	private static void DrawRunCheats(ImGui gui)
	{
		AthCtx ctx = Plugin.Instance.Services.RunOverlay.ActiveRun?.Ctx;
		bool running = ctx != null && ctx.CurrentLevel != null && !ctx.IsOver;
		ImRect row;

		Heading(gui, "RUN CHEATS   the run stays out of the real history");
		row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 3), UiIcon.Stopwatch, "+5 Minutes",
			    Color.Style.Action.Resume, running))
		{
			AddTime(ctx, _cheatMinutesMs);
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 3), UiIcon.Hourglass, "-5 Minutes",
			    Color.Style.Action.Stop, running))
		{
			AddTime(ctx, -_cheatMinutesMs);
		}

		if (!UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 2, 3), UiIcon.Skip, "+1 Free Skip",
			    Color.Style.Action.Skip, running))
		{
			return;
		}

		ctx.AvaiableFreeSkips++;
		ctx.Cheated = true;
	}

	private static void AddTime(AthCtx ctx, int milliseconds)
	{
		ctx.CurrentLevel.TimeBonusMs += milliseconds;
		ctx.Cheated = true;
	}

	/// <summary>
	///     Like a New User: from the next start ATH keeps its settings and progress in files of their own and starts
	///     as on its first day; Reset All Progress there only clears those. Back to My Progress returns.
	/// </summary>
	private static void DrawProfile(ImGui gui)
	{
		bool next = Developer.FreshProfileNext;
		string label = next ? "Back to My Progress" : "Like a New User";

		Heading(gui, Developer.FreshProfile ? "PROFILE   fresh, your progress is safe" : "PROFILE   your own");

		if (next != Developer.FreshProfile)
		{
			UiText.Paragraph(gui, "Restart Zeepkist to switch.", Color.Style.Status.Warning);
		}

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.People, label, Color.Style.Action.Restart))
		{
			return;
		}

		Developer.SetFreshProfileNext(!next);
		FrogNotification.Info("Restart Zeepkist to switch the profile", 5f);
	}

	private static void Heading(ImGui gui, string title)
	{
		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _headingRows), title);
	}
}
