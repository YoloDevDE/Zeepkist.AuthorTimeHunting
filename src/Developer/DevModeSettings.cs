using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Master.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     The Devmode part of the Developer settings, only in a Debug build: its switch, and while it is on the
///     debug options - every trophy for a moment, the debug numbers, cheats for the run, and a fresh profile.
/// </summary>
public static class DevModeSettings
{
	private const int _cheatMinutesMs = 5 * 60 * 1000;

	private const string _devModeHint = "Debug options, only in a dev build. Nothing here is meant as progress: what "
	                                    + "it shows lasts until the game restarts, and a hunt a cheat touched stays out "
	                                    + "of the real history.";

	private const string _allTrophiesHint = "Every trophy shows as earned, to look at or share. Nothing is saved: it "
	                                        + "lasts until the game restarts or Devmode is off.";

	private const string _debugInfoHint = "What a frame costs, ATH's heaviest drawer, the profile and the hunt's state, "
	                                      + "in the top left corner.";

	private const string _trophyDebugHint = "A window with what ATH measures for one trophy, live during a hunt, and "
	                                        + "what is met of it.";

	private const string _debuggedTrophyHint = "The trophy the Trophy Debug window looks at.";

	public static void Draw(ImGui gui)
	{
		if (!Developer.IsDevBuild)
		{
			return;
		}

		UiFields.Group(gui, "DEVMODE");

		bool on = UiFields.Switch(gui, "Devmode", Developer.On, _devModeHint);

		if (on != Developer.On)
		{
			Developer.SetDevMode(on);
		}

		if (!Developer.On)
		{
			return;
		}

		Developer.ShowAllTrophies = UiFields.Switch(gui, "Show All Trophies", Developer.ShowAllTrophies,
			_allTrophiesHint);
		Developer.ShowDebugInfo = UiFields.Switch(gui, "Show Debug Info", Developer.ShowDebugInfo, _debugInfoHint);
		DrawTrophyDebug(gui);
		DrawAnimationTest(gui);
		DrawRunCheats(gui);
		DrawProfile(gui);
	}

	private static void DrawTrophyDebug(ImGui gui)
	{
		Developer.ShowTrophyDebug = UiFields.Switch(gui, "Show Trophy Debug", Developer.ShowTrophyDebug, _trophyDebugHint);

		if (!Developer.ShowTrophyDebug)
		{
			return;
		}

		Developer.DebuggedTrophy = UiFields.Dropdown(gui, "Trophy", Developer.DebuggedTrophy, TrophyDebugWindow.Choices,
			kind => kind.Title, _debuggedTrophyHint);
	}

	/// <summary>The Animation Test, only while no hunt or duel is on: what it plays would get in the way of a real one.</summary>
	private static void DrawAnimationTest(ImGui gui)
	{
		ModServices services = Plugin.Instance.Services;
		bool free = services.RunOverlay.ActiveRun == null && services.Duel.Phase == DuelPhase.Idle
		                                                  && !StateMasterCommunityHunt.IsActive;

		UiFields.Group(gui, "ANIMATIONS   only without a hunt");

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Play, "Open Animation Test", Color.Style.Action.Resume,
			    free))
		{
			return;
		}

		AthRequests.TestAnimations();
	}

	/// <summary>Time on or off the clock and a free skip, while a run is on. The run then stays out of the history.</summary>
	private static void DrawRunCheats(ImGui gui)
	{
		AthCtx ctx = Plugin.Instance.Services.RunOverlay.ActiveRun?.Ctx;
		bool running = ctx != null && ctx.CurrentLevel != null && !ctx.IsOver;
		ImRect row;

		UiFields.Group(gui, "HUNT CHEATS   the hunt stays out of the real history");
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

		UiFields.Group(gui, Developer.FreshProfile ? "PROFILE   fresh, your progress is safe" : "PROFILE   your own");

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
}
