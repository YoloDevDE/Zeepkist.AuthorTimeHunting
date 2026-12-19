using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.UI.Hud;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Play page both ATH menus share: a run left behind to resume or stop, the singleplayer gamemode cards, the
///     chosen mode's rules, Casual's playlist picker, the multiplayer still to come, and the button that starts the hunt.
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

	/// <summary>The gamemode cards in the grid under the main ones, side by side.</summary>
	private readonly int _modeColumns;

	private readonly PlaylistPicker _playlists = new();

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

		IGamemode mode = Plugin.Instance.Services.Gamemodes.Selected;
		ImRect start = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), UiMetrics.ButtonHeight(gui) * _startRows);
		string blocker = Blocker(mode);

		if (blocker != null)
		{
			UiWidgets.Card(gui, start, UiIcon.Play, "Start Hunt", blocker, Color.Style.Action.Resume, false);

			return false;
		}

		return UiWidgets.PrimaryCard(gui, start, UiIcon.Play, "Start Hunt", $"{mode.DisplayName}: {mode.Tagline}",
			Color.Style.Action.Resume);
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
	private static string Blocker(IGamemode mode)
	{
		ModServices services = Plugin.Instance.Services;

		if (services.RunOverlay.ActiveRun != null)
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

	/// <summary>Hunts for a whole lobby at once. None exists yet, so the card is gray.</summary>
	private static void DrawMultiplayer(ImGui gui)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "MULTIPLAYER");

		ImRect card = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), ModeCardHeight(gui));

		UiWidgets.Card(gui, card, UiIcon.People, "Coming soon", "Hunts for a whole lobby at once.", Color.Style.Action.Skip,
			false);
		gui.AddSpacing();
	}

	private void DrawModeGrid(ImGui gui, GamemodeRegistry registry, List<IGamemode> modes)
	{
		for (int first = 0; first < modes.Count; first += _modeColumns)
		{
			ImRect row = gui.AddLayoutRectWithSpacing(gui.GetLayoutWidth(), ModeCardHeight(gui));

			DrawModeRow(gui, registry, row, modes.Skip(first).Take(_modeColumns).ToList(), _modeColumns);
		}
	}

	private static void DrawModeRow(ImGui gui, GamemodeRegistry registry, ImRect row, List<IGamemode> modes,
		int columns)
	{
		for (int column = 0; column < modes.Count; column++)
		{
			DrawModeCard(gui, registry, UiWidgets.Column(gui, row, column, columns), modes[column]);
		}
	}

	private static void DrawModeCard(ImGui gui, GamemodeRegistry registry, ImRect rect, IGamemode mode)
	{
		bool chosen = ReferenceEquals(mode, registry.Selected);

		if (!UiWidgets.ModeCard(gui, rect, (square, colour) => DrawModeSymbol(gui, square, colour, mode),
			    mode.DisplayName, mode.Tagline, Color.Style.Action.Skip, chosen))
		{
			return;
		}

		registry.Selected = mode;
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
