using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.States.Community;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using Imui.Style;
using ZeepkistClient;
using ZeepkistNetworking;
using ZeepSDK.UI;
using Logger = AuthorTimeHunting.Util.Logger;
using Random = UnityEngine.Random;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The developer panel: what the run and the level pool actually think is going on, and the
///     shortcuts that make testing a change survivable, such as handing out medals.
/// </summary>
public class DebugPanel : IZeepGUIDrawer
{
	private const string _windowTitle = "ATH Debug";

	private const float _widthFraction = 0.23f;
	private const float _minWidth = 345f;
	private const float _maxWidth = 495f;

	private const ImWindowFlag _windowFlags = ImWindowFlag.NoCloseButton | ImWindowFlag.NoResizing;

	private const float _spread = 1.5f;

	private const int _msPerMinute = 60000;

	/// <summary>The most the clock can be moved by hand either way, in minutes.</summary>
	private const int _maxAdjustMinutes = 600;

	private const int _maxAttempts = 9999;

	/// <summary>How many of the drawers the performance section lists, the most expensive first.</summary>
	private const int _costliest = 5;

	/// <summary>How many trophies of each tier the fake recap hands out.</summary>
	private const int _fakeCardsPerTier = 5;

	/// <summary>Whether the trophy collection shows the Mythic cards not earned yet, instead of their backs.</summary>
	private static bool _unveilMythics;

	private static readonly DebugTab[] _tabs =
	[
		DebugTab.Performance, DebugTab.Game, DebugTab.Run, DebugTab.Pool, DebugTab.Cheats, DebugTab.Fakes
	];

	private float _contentHeight;
	private bool _mouseOverWindow;
	private DebugTab _tab;

	public AthController ActiveRun { get; set; }

	/// <summary>Sampled every frame, shown or not, so the numbers are settled by the time the panel opens.</summary>
	public FrameCost Cost { get; set; }

	/// <summary>How big the panel is drawn against the theme: its width, text and spacing.</summary>
	public float Scale { get; set; } = 0.5f;

	public bool Visible { get; set; }

	public static bool UnveilMythics => _unveilMythics;

	public void OnZeepGUI(ImGui gui)
	{
		Cost?.Sample();
		UiTheme.Read(gui);

		if (!Visible)
		{
			return;
		}

		ImStyleLayout layout = gui.Style.Layout;
		gui.Style.Layout = Scaled(layout);

		try
		{
			Draw(gui);
		}
		catch (Exception e)
		{
			Logger.LogError($"DebugPanel: Draw failed, hiding the panel: {e.Message}\n{e.StackTrace}");
			Visible = false;
		}
		finally
		{
			gui.Style.Layout = layout;
		}
	}

	public void Toggle()
	{
		Visible = !Visible;
	}

	private ImStyleLayout Scaled(ImStyleLayout layout)
	{
		return new ImStyleLayout
		{
			ExtraRowHeight = layout.ExtraRowHeight * Scale,
			TextSize = layout.TextSize * Scale,
			Spacing = layout.Spacing * Scale,
			InnerSpacing = layout.InnerSpacing * Scale,
			Indent = layout.Indent * Scale
		};
	}

	private void Draw(ImGui gui)
	{
		float width = UiMetrics.Width(gui, _widthFraction * Scale, _minWidth * Scale, _maxWidth * Scale);

		ImRect rect = ImWindowPlacement.PlaceAutoSized(gui, _windowTitle.AsSpan(), width, Height(gui),
			ImWindowAnchor.MiddleLeft);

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
			DrawTabs(gui);
			DrawPage(gui, ActiveRun);

			_contentHeight = UiMetrics.ContentHeight(gui);
		}
		finally
		{
			gui.EndWindow();
		}
	}

	private void DrawTabs(ImGui gui)
	{
		ImRect row = UiMetrics.Row(gui, 1f);

		for (int i = 0; i < _tabs.Length; i++)
		{
			DrawTab(gui, UiWidgets.Column(gui, row, i, _tabs.Length), _tabs[i]);
		}
	}

	private void DrawTab(ImGui gui, ImRect rect, DebugTab tab)
	{
		if (!ImTabsPane.TabBarButton(gui, gui.GetNextControlId(), tab == _tab, TabLabel(tab).AsSpan(), rect))
		{
			return;
		}

		_tab = tab;
	}

	private static string TabLabel(DebugTab tab)
	{
		return tab switch
		{
			DebugTab.Performance => "FPS",
			_ => tab.ToString()
		};
	}

	private void DrawPage(ImGui gui, AthController run)
	{
		switch (_tab)
		{
			case DebugTab.Game:
				DrawGameState(gui);
				return;
			case DebugTab.Run:
				DrawRunState(gui, run);
				return;
			case DebugTab.Pool:
				DrawLevelPool(gui, run);
				return;
			case DebugTab.Cheats:
				DrawTweaks(gui, run);
				DrawActions(gui, run);
				DrawRevealTest(gui);
				return;
			case DebugTab.Fakes:
				DrawFakePlayers(gui);
				return;
			default:
				DrawPerformance(gui);
				return;
		}
	}

	/// <summary>The frame, ATH's share of it, the garbage collections, and the drawers that cost the most.</summary>
	private void DrawPerformance(ImGui gui)
	{
		if (Cost == null)
		{
			return;
		}

		float frame = Math.Max(0.001f, Cost.FrameMs);

		gui.Separator("PERFORMANCE".AsSpan());
		UiWidgets.BeginLines(gui);
		Line(gui, "FPS", $"{Number(1000f / frame, "0")} ({Number(frame, "0.0")} ms)");
		Line(gui, "ATH drawing", $"{Number(Cost.DrawMs, "0.00")} ms ({Number(Cost.DrawMs / frame * 100f, "0")}%)");
		Line(gui, "GC per second", UiNumbers.Text(Cost.CollectionsPerSecond));

		foreach (TimedDrawer drawer in Cost.Drawers.OrderByDescending(drawer => drawer.AverageMs).Take(_costliest))
		{
			Line(gui, drawer.Name, $"{Number(drawer.AverageMs, "0.00")} ms, peak {Number(drawer.PeakMs, "0.00")}");
		}

		gui.EndTable();
		gui.AddSpacing();
	}

	private static string Number(float value, string format)
	{
		return value.ToString(format, CultureInfo.InvariantCulture);
	}

	private static void DrawGameState(ImGui gui)
	{
		gui.Separator("GAME".AsSpan());
		UiWidgets.BeginLines(gui);
		Line(gui, "Lobby", GameStateObserver.LobbyState.ToString());
		Line(gui, "Online", GameStateObserver.IsInOnlineLobby.ToString());
		Line(gui, "Racing", GameStateObserver.IsRacing.ToString());
		Line(gui, "Level ready", GameStateObserver.IsLevelReady.ToString());
		Line(gui, "Playlist", PlaylistPosition());
		gui.EndTable();
		gui.AddSpacing();
	}

	private static string PlaylistPosition()
	{
		ZeepkistLobby lobby = ZeepkistNetwork.CurrentLobby;

		if (lobby?.Playlist == null)
		{
			return "no lobby";
		}

		return $"{lobby.CurrentPlaylistIndex + 1} / {lobby.Playlist.Count}";
	}

	private static void DrawRunState(ImGui gui, AthController run)
	{
		gui.Separator("RUN".AsSpan());

		if (run == null)
		{
			gui.Text("idle".AsSpan(), UiText.Muted(gui));
			gui.AddSpacing();
			return;
		}

		AthCtx ctx = run.Ctx;

		UiWidgets.BeginLines(gui);
		Line(gui, "State", run.CurrentLeafState?.GetType().Name ?? "none");
		Line(gui, "Gamemode", run.Gamemode.DisplayName);
		Line(gui, "Paused", ctx.IsPaused.ToString());
		Line(gui, "Clock", ctx.CurrentLevel != null && ctx.CurrentLevel.IsTiming ? "running" : "stopped");
		Line(gui, "Remaining", TimeFormatter.FormatDuration((int)ctx.GetRemainingTime().TotalMilliseconds));
		Line(gui, "Levels", UiNumbers.Text(ctx.Levels.Count));
		Line(gui, "AT/Gold/Pen", $"{ctx.AuthorMedals} / {ctx.GoldMedals} / {ctx.Penalties}");
		Line(gui, "Free skips", UiNumbers.Text(ctx.AvaiableFreeSkips));
		Line(gui, "Duplicates", UiNumbers.Text(ctx.ConsecutiveDuplicateCount));
		Line(gui, "Broken in a row", UiNumbers.Text(ctx.ConsecutiveBrokenCount));
		gui.EndTable();
		gui.AddSpacing();
	}

	private static void DrawLevelPool(ImGui gui, AthController run)
	{
		gui.Separator("LEVEL POOL".AsSpan());

		if (run == null)
		{
			gui.Text("no run".AsSpan(), UiText.Muted(gui));
			gui.AddSpacing();
			return;
		}

		RandomLevelService pool = run.RandomLevels;

		UiWidgets.BeginLines(gui);
		Line(gui, "This level", pool.SourceOf(run.Ctx.CurrentLevel?.LevelUid) ?? "lobby playlist");
		Line(gui, "Last batch", pool.LastSource ?? "not fetched yet");
		Line(gui, "Cached", UiNumbers.Text(pool.CachedCount));
		Line(gui, "Drawn", UiNumbers.Text(pool.PlayedCount));
		Line(gui, "Seen", UiNumbers.Text(pool.FetchedCount));
		Line(gui, "Last", pool.LastDrawn ?? "none");
		gui.EndTable();

		if (gui.Button("Fetch a level".AsSpan()))
		{
			_ = TestDrawAsync(pool);
		}

		gui.AddSpacing();
	}

	private static async Task TestDrawAsync(RandomLevelService pool)
	{
		try
		{
			OnlineZeeplevel level = await pool.DrawRandomLevelAsync();
			FrogNotification.Success($"Drew '{level.Name}' by {level.Author}");
		}
		catch (Exception e)
		{
			FrogNotification.Error($"Draw failed: {e.Message}");
			Logger.LogError($"DebugPanel: Test draw failed: {e.Message}\n{e.StackTrace}");
		}
	}

	/// <summary>The run's clock and the level's attempts, nudged with the arrows or typed in.</summary>
	private static void DrawTweaks(ImGui gui, AthController run)
	{
		gui.Separator("TWEAK THE RUN".AsSpan());

		if (run?.Ctx.CurrentLevel == null)
		{
			gui.Text("No level loaded.".AsSpan(), UiText.Muted(gui));
			gui.AddSpacing();
			return;
		}

		AthCtx ctx = run.Ctx;

		ctx.TimeAdjustment = Number(gui, "Clock +/- (min)", ctx.TimeAdjustment / _msPerMinute, -_maxAdjustMinutes,
			_maxAdjustMinutes) * _msPerMinute;
		ctx.CurrentLevel.Attempt = Number(gui, "Attempts", ctx.CurrentLevel.Attempt, 0, _maxAttempts);

		gui.AddSpacing();
	}

	/// <summary>A label and a number with arrows beside it, which can also be typed into.</summary>
	private static int Number(ImGui gui, string label, int value, int min, int max)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect labelRect = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect valueRect);

		UiText.Left(gui, label, UiText.Muted(gui), labelRect);
		ImNumericEdit.NumericEdit(gui, ref value, valueRect, "0".AsSpan(), 1, min, max);

		return value;
	}

	private static void DrawActions(ImGui gui, AthController run)
	{
		gui.Separator("GRANT A TIME".AsSpan());

		if (run?.Ctx.CurrentLevel == null)
		{
			gui.Text("No level loaded.".AsSpan(), UiText.Muted(gui));
			return;
		}

		Level level = run.Ctx.CurrentLevel;

		if (gui.Button("Target".AsSpan()))
		{
			Grant(run, (float)level.TargetTime - Random.Range(0.05f, _spread));
		}

		if (gui.Button("Gold".AsSpan()))
		{
			Grant(run, (float)level.GoldTime - Random.Range(0.05f, _spread));
		}

		if (gui.Button("Missed".AsSpan()))
		{
			Grant(run, (float)level.GoldTime + Random.Range(0.05f, _spread));
		}

		gui.Text("Only improvements stick.".AsSpan(), UiText.Muted(gui));
	}

	/// <summary>Recaps with made-up trophies, to watch how they come on.</summary>
	private static void DrawRevealTest(ImGui gui)
	{
		gui.Separator("TROPHY REVEAL".AsSpan());

		if (gui.Button("Fake recap: Legendary + Mythic".AsSpan()))
		{
			ShowFakeRecap(TrophyTier.Legendary);
		}

		if (gui.Button("Fake recap: every tier".AsSpan()))
		{
			ShowFakeRecap(TrophyTier.Common);
		}

		gui.Checkbox(ref _unveilMythics, "Show hidden Mythic cards in the collection".AsSpan());
	}

	/// <summary>
	///     The recap over the race for a made-up run: the last run in History, or an empty one, with
	///     <see cref="_fakeCardsPerTier" /> trophies of every tier from <paramref name="lowest" /> up, a tier's kinds
	///     repeated where it has fewer.
	/// </summary>
	public static void ShowFakeRecap(TrophyTier lowest)
	{
		Plugin.Instance.Services.Recap.Show(null, FakeReport(lowest), true);
	}

	private static RunReportView FakeReport(TrophyTier lowest)
	{
		RunRecord last = Plugin.Instance.Services.History.Records.LastOrDefault();
		List<string> levels = (last?.Levels ?? []).Select(level => level.Uid).Where(uid => !string.IsNullOrEmpty(uid))
			.Take(2).ToList();
		List<RunAward> awards = TrophyCatalog.All.Where(kind => kind.Tier >= lowest).GroupBy(kind => kind.Tier)
			.SelectMany(tier => FakeTier(tier.ToList(), levels)).ToList();

		return RunReportView.FromRecord(last ?? new RunRecord()).WithAwards(awards);
	}

	private static IEnumerable<RunAward> FakeTier(List<TrophyKind> kinds, List<string> levels)
	{
		return Enumerable.Range(0, _fakeCardsPerTier).Select(i => kinds[i % kinds.Count]).Select((kind, i) =>
			new RunAward(kind, UiNumbers.Text(i + 1), "made up for the debug panel's fake recap", "Dummy trophy", levels,
				TrophyCatalog.ColorOf(kind.Tier)));
	}

	/// <summary>
	///     Made-up players for the hunt this machine hosts: they drive times, take the medal and show on the server
	///     message and the Team Panel like real ones.
	/// </summary>
	private static void DrawFakePlayers(ImGui gui)
	{
		ModServices services = Plugin.Instance.Services;
		CommunityController hunt = services.CommunityRun.Hunt;
		FakePlayers fakes = services.FakePlayers;

		gui.Separator($"FAKE PLAYERS ({fakes.Players.Count})".AsSpan());

		if (hunt == null || !hunt.Racing)
		{
			gui.Text("Only while a Community Medal Hunt you host races a level.".AsSpan(), UiText.Muted(gui));
			return;
		}

		double target = hunt.Ctx.TargetTime;
		ImRect row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.Button(gui, UiWidgets.Column(gui, row, 0, 2), "Add"))
		{
			fakes.Add();
		}

		if (UiWidgets.Button(gui, UiWidgets.Column(gui, row, 1, 2), "Remove all"))
		{
			fakes.Clear();
		}

		row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.Button(gui, UiWidgets.Column(gui, row, 0, 2), "Drive a time"))
		{
			fakes.Drive(target);
		}

		if (UiWidgets.Button(gui, UiWidgets.Column(gui, row, 1, 2), "Take the medal"))
		{
			fakes.TakeMedal(target);
		}
	}

	private static void Grant(AthController run, float time)
	{
		Level level = run.Ctx.CurrentLevel;
		float clamped = Math.Max(0.001f, time);

		level.PersonalBestTime = clamped;
		run.Ctx.LastRunTime = clamped;
		run.Ctx.LastRunMedalStatus = level.MedalFor(clamped);

		FrogNotification.Info($"Granted {TimeFormatter.FormatTime(clamped)} -> {level.StatusString}");
	}

	private static void Line(ImGui gui, string label, string value)
	{
		UiWidgets.Line(gui, label, value, UiText.Default(gui));
	}

	private float Height(ImGui gui)
	{
		return UiMetrics.WindowHeight(gui, _contentHeight, 22f);
	}
}
