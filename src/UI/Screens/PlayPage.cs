using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Master.States;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Play page both ATH menus share: a run left behind to resume or stop, the singleplayer gamemode cards, the
///     chosen mode's rules, Casual's playlist picker, the Community Medal Hunt with its rules, and the button that
///     starts the hunt.
/// </summary>
public class PlayPage
{
	/// <summary>Normal and Classic, side by side in the first row of gamemode cards.</summary>
	private const int _mainModes = 2;

	/// <summary>How tall a gamemode card is, in button heights. Tall enough for its name and a tagline.</summary>
	private const float _modeCardRows = 2.2f;

	/// <summary>How much taller the row of main modes is than the grid under it.</summary>
	private const float _mainModeScale = 1.25f;

	/// <summary>How tall Start Hunt is, in button heights. Tall enough for its word and why it is gray.</summary>
	private const float _startRows = 1.8f;

	/// <summary>The medals a Community Medal Hunt can be after, fastest first.</summary>
	private static readonly HuntMedal[] _goals =
	[
		HuntMedal.WorldRecord, HuntMedal.Apex, HuntMedal.Expert, HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver,
		HuntMedal.Bronze
	];

	/// <summary>The gamemode cards in the grid under the main ones, side by side.</summary>
	private readonly int _modeColumns;

	private readonly PlaylistPicker _playlists = new();

	/// <summary>Whether the Community Medal Hunt is chosen instead of a singleplayer gamemode.</summary>
	private bool _multiplayer;

	public PlayPage(int modeColumns)
	{
		_modeColumns = modeColumns;
	}

	/// <summary>Whether the page shows Casual's playlists instead of the gamemodes.</summary>
	public bool PickingPlaylist { get; private set; }

	/// <returns>True when Start Hunt was pressed.</returns>
	public bool Draw(ImGui gui)
	{
		if (PickingPlaylist)
		{
			DrawPlaylists(gui);

			return false;
		}

		DrawUnfinishedRun(gui);
		DrawGamemode(gui);
		DrawMultiplayer(gui);

		ImRect start = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), UiMetrics.ButtonHeight(gui) * _startRows);
		string blocker = Blocker();

		if (blocker != null)
		{
			UiWidgets.Card(gui, start, UiIcon.Play, "Start Hunt", blocker, Color.Style.Action.Resume, false);

			return false;
		}

		return UiWidgets.PrimaryCard(gui, start, UiIcon.Play, "Start Hunt", StartCaption(), Color.Style.Action.Resume);
	}

	/// <summary>Starts what the page has chosen: the Community Medal Hunt or the singleplayer gamemode.</summary>
	public void Start()
	{
		if (_multiplayer)
		{
			AthRequests.StartCommunity();
			return;
		}

		AthRequests.Start();
	}

	/// <summary>Back from the playlists to the gamemodes.</summary>
	public void ClosePlaylists()
	{
		PickingPlaylist = false;
	}


	/// <summary>
	///     Why no hunt can start right now, or null when one can. Casual needs a playlist to drive; every other mode
	///     draws its own levels.
	/// </summary>
	private static string SingleplayerBlocker(IGamemode mode)
	{
		ModServices services = Plugin.Instance.Services;

		if (services.RunOverlay.ActiveRun != null || StateMasterCommunityHunt.IsActive)
		{
			return "A hunt is already running.";
		}

		if (services.Snapshots.Saved != null)
		{
			return "Resume or stop the run above first.";
		}

		CasualGamemode casual = mode as CasualGamemode;

		if (casual != null && casual.Playlist == null)
		{
			return "Pick a playlist first.";
		}

		return null;
	}

	/// <summary>Why the Community Medal Hunt cannot start right now, or null when it can.</summary>
	private static string CommunityBlocker()
	{
		ModServices services = Plugin.Instance.Services;

		if (services.RunOverlay.ActiveRun != null || StateMasterCommunityHunt.IsActive)
		{
			return "A hunt is already running.";
		}

		if (!GameStateObserver.IsLobbyHost)
		{
			return "Host a lobby first.";
		}

		if (!services.Community.RandomPlaylist && services.Community.Playlist == null)
		{
			return "Pick a playlist first.";
		}

		return null;
	}

	/// <summary>Only the level pool knows the medals past the author; a playlist level falls back to its author time.</summary>
	private static string GoalTagline(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord or HuntMedal.Apex or HuntMedal.Expert => "Random levels only",
			_ => "On every level"
		};
	}

	/// <summary>The number the chosen level advance needs. A quota also needs the most a level may run.</summary>
	private static void DrawAdvanceValue(ImGui gui, CommunitySettings settings)
	{
		switch (settings.Advance)
		{
			case LevelAdvance.SnipeWindow:
				settings.SnipeSeconds = UiFields.Number(gui, "Snipe window (seconds)", settings.SnipeSeconds, 5, 5, 300);
				break;
			case LevelAdvance.FixedTimer:
				settings.LevelMinutes = UiFields.Number(gui, "Minutes per level", settings.LevelMinutes, 1, 1, 30);
				break;
			case LevelAdvance.Quota:
				settings.QuotaPercent = UiFields.Number(gui, "Quota (% of the lobby)", settings.QuotaPercent, 5, 5, 100);
				settings.LevelMinutes = UiFields.Number(gui, "At most (minutes per level)", settings.LevelMinutes, 1, 1, 30);
				break;
		}
	}

	private static void DrawAdvanceCard(ImGui gui, CommunitySettings settings, ImRect rect, LevelAdvance advance,
		UiIcon icon, string title, string tagline)
	{
		if (!UiWidgets.ModeCard(gui, rect, (square, colour) => UiIcons.Draw(gui, square, icon, colour), title, tagline,
			    Color.Style.Action.Skip, settings.Advance == advance))
		{
			return;
		}

		settings.Advance = advance;
	}

	private static void DrawGoalCard(ImGui gui, CommunitySettings settings, ImRect rect, HuntMedal medal)
	{
		MedalArt medals = Plugin.Instance.Services.Medals;

		if (!UiWidgets.ModeCard(gui, rect, (square, colour) => UiWidgets.Medal(gui, square, medals.Of(medal), colour),
			    RunSettings.NameOf(medal), GoalTagline(medal), Color.Style.Action.Skip, settings.Goal == medal))
		{
			return;
		}

		settings.Goal = medal;
	}

	/// <summary>A run a quit or a lost connection left behind. No new hunt starts until it is resumed or stopped.</summary>
	private static void DrawUnfinishedRun(ImGui gui)
	{
		ModServices services = Plugin.Instance.Services;
		RunSnapshot saved = services.Snapshots.Saved;

		if (saved == null || services.RunOverlay.ActiveRun != null)
		{
			return;
		}

		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "ATH RUN DETECTED");
		UiText.Paragraph(gui, services.Snapshots.Summary(services.Gamemodes), Color.Style.Text.Muted);

		ImRect row = UiMetrics.ButtonRow(gui);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 2), UiIcon.Play, "Resume",
			    Color.Style.Action.Resume))
		{
			AthRequests.Resume();
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 2), UiIcon.Stop, "Stop", Color.Style.Action.Stop))
		{
			RunArchive.SaveAbandoned(services);
		}

		gui.AddSpacing();
	}

	/// <summary>Why no hunt can start right now, or null when one can.</summary>
	private string Blocker()
	{
		if (_multiplayer)
		{
			return CommunityBlocker();
		}

		return SingleplayerBlocker(Plugin.Instance.Services.Gamemodes.Selected);
	}

	private string StartCaption()
	{
		if (_multiplayer)
		{
			return "Community Medal Hunt: the whole lobby hunts together.";
		}

		IGamemode mode = Plugin.Instance.Services.Gamemodes.Selected;

		return $"{mode.DisplayName}: {mode.Tagline}";
	}

	private void DrawPlaylists(ImGui gui)
	{
		if (!_playlists.Draw(gui))
		{
			return;
		}

		PickingPlaylist = false;
	}

	/// <summary>
	///     The main mode on its own card in the middle, the others in a grid under it, then what the chosen one is
	///     and its settings.
	/// </summary>
	private void DrawGamemode(ImGui gui)
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;

		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "SINGLEPLAYER");
		UiText.Paragraph(gui, "Online like every hunt, but in a lobby of your own: nobody else races it.",
			Color.Style.Text.Muted);

		ImRect main = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), ModeCardHeight(gui) * _mainModeScale);

		DrawModeRow(gui, registry, main, registry.All.Take(_mainModes).ToList(), _mainModes);
		DrawModeGrid(gui, registry, registry.All.Skip(_mainModes).ToList());

		if (_multiplayer)
		{
			return;
		}

		UiText.Paragraph(gui, registry.Selected.Description, Color.Style.Text.Muted);
		gui.AddSpacing();

		switch (registry.Selected)
		{
			case CustomGamemode custom:
				DrawCustom(gui, custom);
				break;
			case CasualGamemode casual:
				DrawCasual(gui, casual);
				break;
		}
	}

	/// <summary>
	///     The Community Medal Hunt, for the whole lobby at once. A running one can be stopped here; the chosen one
	///     shows its rules.
	/// </summary>
	private void DrawMultiplayer(ImGui gui)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "MULTIPLAYER");
		UiText.Paragraph(gui, "In the lobby you host, open to anyone. Only you need the mod.", Color.Style.Text.Muted);
		DrawCommunityStop(gui);

		ImRect card = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), ModeCardHeight(gui));

		if (UiWidgets.ModeCard(gui, card, (square, colour) => UiIcons.Draw(gui, square, UiIcon.People, colour),
			    "Community Medal Hunt", "The whole lobby hunts together.", Color.Style.Action.Skip, _multiplayer))
		{
			_multiplayer = true;
		}

		if (!_multiplayer)
		{
			gui.AddSpacing();
			return;
		}

		DrawCommunity(gui, Plugin.Instance.Services.Community);
	}

	private static void DrawCommunityStop(ImGui gui)
	{
		if (!StateMasterCommunityHunt.IsActive)
		{
			return;
		}

		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Stop, "Stop Community Hunt",
			    Color.Style.Action.Stop))
		{
			return;
		}

		AthRequests.Stop();
	}

	/// <summary>The Community Hunt's rules: the medal, the clock, the levels and when the next one comes.</summary>
	private void DrawCommunity(ImGui gui, CommunitySettings settings)
	{
		UiText.Paragraph(gui, "Every medal anyone takes counts for the team; the player with the most wins. Players "
		                      + "without the mod follow it on the server message, the leaderboard and the chat.",
			Color.Style.Text.Muted);
		gui.AddSpacing();

		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "TARGET MEDAL");
		DrawGoals(gui, settings);

		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "COMMUNITY RULES");
		settings.DurationMinutes = UiFields.Number(gui, "Duration (minutes)", settings.DurationMinutes, 5, 5, 240);
		settings.RandomPlaylist = UiFields.Toggle(gui, "Random levels", settings.RandomPlaylist);
		DrawCommunityPlaylist(gui, settings);
		gui.AddSpacing();

		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "NEXT LEVEL");
		DrawAdvances(gui, settings);
		DrawAdvanceValue(gui, settings);
		gui.AddSpacing();
	}

	private void DrawCommunityPlaylist(ImGui gui, CommunitySettings settings)
	{
		if (settings.RandomPlaylist)
		{
			return;
		}

		settings.Playlist = _playlists.Picked();
		DrawPlaylistButton(gui, settings.Playlist);
	}

	private void DrawGoals(ImGui gui, CommunitySettings settings)
	{
		for (int first = 0; first < _goals.Length; first += _modeColumns)
		{
			ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), ModeCardHeight(gui));

			DrawGoalRow(gui, settings, row, _goals.Skip(first).Take(_modeColumns).ToList());
		}
	}

	private void DrawGoalRow(ImGui gui, CommunitySettings settings, ImRect row, List<HuntMedal> medals)
	{
		for (int column = 0; column < medals.Count; column++)
		{
			DrawGoalCard(gui, settings, UiWidgets.Column(gui, row, column, _modeColumns), medals[column]);
		}
	}

	private static void DrawAdvances(ImGui gui, CommunitySettings settings)
	{
		ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), ModeCardHeight(gui));

		DrawAdvanceCard(gui, settings, UiWidgets.Column(gui, row, 0, 3), LevelAdvance.SnipeWindow, UiIcon.Stopwatch,
			"Snipe Window", "The first medal starts a countdown.");
		DrawAdvanceCard(gui, settings, UiWidgets.Column(gui, row, 1, 3), LevelAdvance.FixedTimer, UiIcon.Hourglass,
			"Fixed Timer", "Every level runs as long.");
		DrawAdvanceCard(gui, settings, UiWidgets.Column(gui, row, 2, 3), LevelAdvance.Quota, UiIcon.People, "Quota",
			"Enough of the lobby has it.");
	}

	private void DrawModeGrid(ImGui gui, GamemodeRegistry registry, List<IGamemode> modes)
	{
		for (int first = 0; first < modes.Count; first += _modeColumns)
		{
			ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), ModeCardHeight(gui));

			DrawModeRow(gui, registry, row, modes.Skip(first).Take(_modeColumns).ToList(), _modeColumns);
		}
	}

	private void DrawModeRow(ImGui gui, GamemodeRegistry registry, ImRect row, List<IGamemode> modes, int columns)
	{
		for (int column = 0; column < modes.Count; column++)
		{
			DrawModeCard(gui, registry, UiWidgets.Column(gui, row, column, columns), modes[column]);
		}
	}

	private void DrawModeCard(ImGui gui, GamemodeRegistry registry, ImRect rect, IGamemode mode)
	{
		bool chosen = !_multiplayer && ReferenceEquals(mode, registry.Selected);

		if (!UiWidgets.ModeCard(gui, rect, (square, colour) => DrawModeSymbol(gui, square, colour, mode),
			    mode.DisplayName, mode.Tagline, Color.Style.Action.Skip, chosen))
		{
			return;
		}

		registry.Selected = mode;
		_multiplayer = false;
	}

	/// <summary>
	///     The mode's icon. A mode without one shows the game's coin when its levels have no record yet, and the
	///     medal it hunts otherwise.
	/// </summary>
	private static void DrawModeSymbol(ImGui gui, ImRect square, Color32 colour, IGamemode mode)
	{
		if (mode.Icon != UiIcon.None)
		{
			UiIcons.Draw(gui, square, mode.Icon, colour);
			return;
		}

		MedalArt medals = Plugin.Instance.Services.Medals;
		RunSettings settings = mode.CreateSettings();

		if (settings.Pool == LevelPool.NoRecords)
		{
			UiWidgets.Medal(gui, square, medals.Coin, colour);
			return;
		}

		UiWidgets.Medal(gui, square, medals.Of(settings.Goal), colour);
	}

	private static void DrawCustom(ImGui gui, CustomGamemode custom)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "CUSTOM RULES");
		custom.DurationMinutes = UiFields.Number(gui, "Duration (minutes)", custom.DurationMinutes, 5, 5, 240);
		custom.PenaltySeconds = UiFields.Number(gui, "Penalty per Skip (seconds)", custom.PenaltySeconds, 15, 0, 1800);
		custom.FreeSkips = UiFields.Number(gui, "Free Skips", custom.FreeSkips, 1, 0, 10);
		gui.AddSpacing();
	}

	/// <summary>
	///     The playlist first, which the hunt cannot start without. The clock is off by default; turned on, it brings
	///     the same rules Custom has.
	/// </summary>
	private void DrawCasual(ImGui gui, CasualGamemode casual)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "CASUAL RULES");
		casual.Playlist = _playlists.Picked();
		DrawPlaylistButton(gui, casual.Playlist);
		casual.Clock = UiFields.Toggle(gui, "Clock", casual.Clock);

		if (!casual.Clock)
		{
			gui.AddSpacing();
			return;
		}

		casual.DurationMinutes = UiFields.Number(gui, "Duration (minutes)", casual.DurationMinutes, 5, 5, 240);
		casual.PenaltySeconds = UiFields.Number(gui, "Penalty per Skip (seconds)", casual.PenaltySeconds, 15, 0, 1800);
		casual.FreeSkips = UiFields.Number(gui, "Free Skips", casual.FreeSkips, 1, 0, 10);
		gui.AddSpacing();
	}

	/// <summary>Which playlist the hunt drives, as a button that opens the picker for another.</summary>
	private void DrawPlaylistButton(ImGui gui, PlaylistSaveJSON playlist)
	{
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Playlist, PlaylistLabel(playlist),
			    Color.Style.Action.Skip))
		{
			return;
		}

		_playlists.Open();
		PickingPlaylist = true;
	}

	private static string PlaylistLabel(PlaylistSaveJSON playlist)
	{
		if (playlist == null)
		{
			return "Pick a playlist";
		}

		return $"Playlist: {playlist.name} ({playlist.levels.Count} levels)";
	}

	private static float ModeCardHeight(ImGui gui)
	{
		return UiMetrics.ButtonHeight(gui) * _modeCardRows;
	}
}
