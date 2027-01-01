using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Service;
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
	private const string _devModeHint = "Debug options, only in a dev build. Nothing here is meant as progress: what "
	                                    + "it shows lasts until the game restarts, and a hunt a cheat touched stays out "
	                                    + "of the real history.";

	private const string _allTrophiesHint = "Every trophy shows as earned, to look at or share. Nothing is saved: it "
	                                        + "lasts until the game restarts or Devmode is off.";

	private const string _debugInfoHint = "What a frame costs, ATH's heaviest drawer, the profile and the hunt's state, "
	                                      + "in the top left corner.";

	private const string _trophyDebugHint = "A window with what ATH measures for one trophy, live during a hunt, and "
	                                        + "what is met of it.";

	private const string _testLevelsHint = "Every random hunt you start draws ATH All Test first, then only short, easy levels. "
	                                       + "Such a hunt stays out of the real history. On again after every restart.";

	private const string _testAttemptsHint = "The test hunts below give every level this many attempts, whatever their gamemode "
	                                         + "says. Not in multiplayer.";

	private const string _screenshotTourLabel = "Screenshot Tour";

	private const int _firstTestAttempts = 3;

	private const int _mostTestAttempts = 99;

	private const int _testColumns = 2;

	private const string _lockControlsHint =
		"The game ignores every controller, for a second PC that gets the same one. Keyboard "
		+ "and mouse still work. It stays on after a restart.";

	private const string _huntDebugHint =
		"A window that changes the running hunt: times, the clock, the level, lives and cards. The "
		+ "hunt does the rest itself. Such a hunt stays out of the real history.";

	private const string _networkLogHint = "A window with everything ATH sends and gets, to whom and when, each connection's "
	                                       + "ping, and both as graphs of the last minute.";

	private const string _screenshotTourHint =
		"Brings up every menu and HUD element and has Steam take a picture of each. Start it "
		+ "in the main menu and leave the mouse alone. Hold Escape to stop.";

	private const string _debuggedTrophyHint = "The trophy the Trophy Debug window looks at.";

	/// <summary>What testing needs on a PC with a beta too. A release has none of it.</summary>
	public static void DrawTesting(ImGui gui)
	{
		if (!Developer.IsTestBuild)
		{
			return;
		}

		UiFields.Group(gui, "TESTING   only in betas");

		bool locks = UiFields.Switch(gui, "Lock Controls", Developer.LockControls, _lockControlsHint);

		if (locks == Developer.LockControls)
		{
			return;
		}

		Developer.SetLockControls(locks);
	}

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
		DrawHuntDebug(gui);
		Developer.ShowNetworkLog = UiFields.Switch(gui, "Show Network Log", Developer.ShowNetworkLog, _networkLogHint);
		DrawTrophyDebug(gui);
		DrawAnimationTest(gui);
		DrawTestHunts(gui);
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

	/// <summary>Whether no hunt or duel is on, which a test would get in the way of.</summary>
	private static bool IsFree()
	{
		ModServices services = Plugin.Instance.Services;

		return services.RunOverlay.ActiveRun == null && services.Duel.Phase == DuelPhase.Idle
		                                             && !StateMasterCommunityHunt.IsActive;
	}

	/// <summary>A short hunt of every main gamemode, and the switch for its levels, which works for any other hunt too.</summary>
	private static void DrawTestHunts(ImGui gui)
	{
		bool unfinished = Plugin.Instance.Services.HasUnfinishedRun;

		UiFields.Group(gui, "TEST HUNTS   5 minutes at most, easy levels, not in the history");

		// A real hunt resumed on the test levels would be lost for the history.
		if (unfinished && !Developer.TestLevels)
		{
			UiText.Paragraph(gui, "Resume or end your unfinished hunt first.", Color.Style.Status.Warning);
			return;
		}

		Developer.TestLevels = UiFields.Switch(gui, "Test Levels", Developer.TestLevels, _testLevelsHint);
		DrawTestAttempts(gui);

		for (int first = 0; first < TestHunts.Gamemodes.Count; first += _testColumns)
		{
			DrawTestRow(gui, first, IsFree() && !unfinished);
		}
	}

	/// <summary>The switch for an attempt limit, and how many once it is on.</summary>
	private static void DrawTestAttempts(ImGui gui)
	{
		int attempts = Developer.TestAttempts;
		bool limited = UiFields.Switch(gui, "Attempt Limit", attempts > 0, _testAttemptsHint);

		if (limited != attempts > 0)
		{
			Developer.SetTestAttempts(limited ? _firstTestAttempts : 0);
			return;
		}

		if (!limited)
		{
			return;
		}

		int wanted = UiFields.Number(gui, "Attempts per Level", attempts, 1, 1, _mostTestAttempts, "", _testAttemptsHint);

		if (wanted == attempts)
		{
			return;
		}

		Developer.SetTestAttempts(wanted);
	}

	private static void DrawTestRow(ImGui gui, int first, bool free)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		for (int column = 0; column < _testColumns; column++)
		{
			(string label, UiIcon icon, string gamemode) = TestHunts.Gamemodes[first + column];

			if (!UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, column, _testColumns), icon, label,
				    Color.Style.Action.Resume, free))
			{
				continue;
			}

			TestHunts.Start(gamemode);
		}
	}

	/// <summary>The Animation Test, only while no hunt or duel is on: what it plays would get in the way of a real one.</summary>
	private static void DrawAnimationTest(ImGui gui)
	{
		UiFields.Group(gui, "ANIMATIONS   only without a hunt");

		DrawScreenshotTour(gui);

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Play, "Open Animation Test", Color.Style.Action.Resume,
			    IsFree()))
		{
			return;
		}

		AthRequests.TestAnimations();
	}

	private static void DrawScreenshotTour(ImGui gui)
	{
		ModServices services = Plugin.Instance.Services;
		ImRect row = UiMetrics.ButtonRow(gui);

		UiFields.Describe(gui, row, _screenshotTourLabel, _screenshotTourHint);

		if (!UiWidgets.IconButton(gui, row, UiIcon.Eye, _screenshotTourLabel, Color.Style.Action.Resume,
			    IsFree() && !services.HasUnfinishedRun))
		{
			return;
		}

		services.ScreenshotTour.Start();
	}

	/// <summary>Hunt Debug opens with its switch, and folds itself after a restart.</summary>
	private static void DrawHuntDebug(ImGui gui)
	{
		bool shown = UiFields.Switch(gui, "Show Hunt Debug", Developer.ShowHuntDebug, _huntDebugHint);

		if (shown == Developer.ShowHuntDebug)
		{
			return;
		}

		Developer.SetShowHuntDebug(shown);
		Plugin.Instance.Services.HuntDebug.Unfold();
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
