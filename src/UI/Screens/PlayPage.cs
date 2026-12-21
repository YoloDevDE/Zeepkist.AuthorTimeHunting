using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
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
///     The Play page both ATH menus share: a run left behind to resume or stop, the preset cards or the setup the
///     player makes their own, the playlist picker, and the button that starts the hunt.
/// </summary>
public class PlayPage
{
	/// <summary>How tall a gamemode card is, in button heights. Tall enough for its name and a tagline.</summary>
	private const float _modeCardRows = 2.2f;

	/// <summary>How tall Start Hunt is, in button heights. Tall enough for its word and why it is gray.</summary>
	private const float _startRows = 1.8f;

	private const int _clockStartMs = 3600000;

	private const int _clockPenaltyMs = 300000;

	/// <summary>The medals a Community Medal Hunt can be after, fastest first.</summary>
	private static readonly HuntMedal[] _goals =
	[
		HuntMedal.WorldRecord, HuntMedal.Apex, HuntMedal.Expert, HuntMedal.Author, HuntMedal.Gold, HuntMedal.Silver,
		HuntMedal.Bronze
	];

	/// <summary>The level pools step 4 offers, in the order of their cards.</summary>
	private static readonly LevelPool[] _pools =
		[LevelPool.Any, LevelPool.UnbeatenAuthor, LevelPool.NoRecords, LevelPool.WithMedals];

	/// <summary>What a playlist does once it is through, in the order of their cards.</summary>
	private static readonly PlaylistEnd[] _playlistEnds = [PlaylistEnd.EndHunt, PlaylistEnd.StartOver, PlaylistEnd.Missed];

	/// <summary>The two answers of a yes or no row, yes first.</summary>
	private static readonly bool[] _yesNo = [true, false];

	/// <summary>Whether the hunt is for the whole lobby: Singleplayer first, then Multiplayer.</summary>
	private static readonly bool[] _players = [false, true];

	private static readonly HuntEnd[] _huntEnds = [HuntEnd.Never, HuntEnd.Medals, HuntEnd.Levels];

	/// <summary>The counts that can end a hunt, without the 0 that means never.</summary>
	private static readonly int[] _endCounts = RuleCode.EndCounts.Where(count => count > 0).ToArray();

	/// <summary>The gamemode cards in the grid under the main ones, side by side.</summary>
	private readonly int _modeColumns;

	private readonly PlaylistPicker _playlists = new();

	/// <summary>The saved playlist last put into the setup, so it is copied in once, not every frame.</summary>
	private PlaylistSaveJSON _appliedPlaylist;

	/// <summary>Why the code typed last was not used, or null.</summary>
	private string _codeError;

	/// <summary>Whether the Community Medal Hunt is chosen instead of a singleplayer gamemode.</summary>
	private bool _multiplayer;

	/// <summary>Whether the setup lists every preset under the one it starts from.</summary>
	private bool _presetListOpen;

	/// <summary>The name the setup is saved under: what the player typed, or the saved setup loaded last.</summary>
	private string _saveName = "";

	/// <summary>The setup's code the field was last filled with, so a changed setup fills it again.</summary>
	private string _shownCode;

	/// <summary>What the code field holds: the setup's code, or what the player typed over it.</summary>
	private string _typedCode = "";

	public PlayPage(int modeColumns)
	{
		_modeColumns = modeColumns;
	}

	/// <summary>Whether the page shows the saved playlists instead of the gamemodes.</summary>
	public bool PickingPlaylist { get; private set; }

	/// <summary>Whether the page shows the setup instead of the preset cards.</summary>
	public bool Customizing { get; private set; }

	/// <summary>Whether Back stays on this page: from the playlists, or from the setup to the presets.</summary>
	public bool CanGoBack => PickingPlaylist || Customizing;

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

		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect start = UiMetrics.CardRow(gui, UiMetrics.ButtonHeight(gui) * _startRows);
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

	/// <summary>Back one level: from the playlists to where they were opened, from the setup to the presets.</summary>
	public void GoBack()
	{
		if (PickingPlaylist)
		{
			PickingPlaylist = false;
			return;
		}

		Customizing = false;
	}

	/// <summary>The preset cards, as a freshly opened page shows them.</summary>
	public void Reset()
	{
		PickingPlaylist = false;
		Customizing = false;
		_presetListOpen = false;
	}

	/// <summary>
	///     Why no hunt can start right now, or null when one can. A setup without random levels needs a playlist to
	///     drive.
	/// </summary>
	private static string SingleplayerBlocker(RunSettings setup)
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

		if (!setup.RandomPlaylist && setup.Playlist.Count == 0)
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

		Section(gui, "ATH RUN DETECTED");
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

		return SingleplayerBlocker(Plugin.Instance.Services.Gamemodes.Setup);
	}

	private string StartCaption()
	{
		if (_multiplayer)
		{
			return "Community Medal Hunt: the whole lobby hunts together.";
		}

		Gamemode mode = Plugin.Instance.Services.Gamemodes.Current();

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

	/// <summary>The preset cards, or the setup while the player makes their own.</summary>
	private void DrawGamemode(ImGui gui)
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;

		if (Customizing)
		{
			DrawSetup(gui, registry);
			return;
		}

		DrawPresets(gui, registry);
	}

	/// <summary>
	///     Every group's presets under its heading, the card that opens the setup, then what the lit card is. A
	///     playlist preset also needs its playlist.
	/// </summary>
	private void DrawPresets(ImGui gui, GamemodeRegistry registry)
	{
		Gamemode current = registry.Current();

		foreach (GamemodeGroup group in registry.Groups)
		{
			Section(gui, group.Name.ToUpperInvariant());
			DrawGrid(gui, group.Variants, ModeCardHeight(gui),
				(rect, preset) => DrawPresetCard(gui, registry, current, rect, preset));
		}

		DrawSavedCards(gui, registry);
		Section(gui, "OR");
		DrawCustomCard(gui, registry, current);
		Section(gui, "MULTIPLAYER");
		DrawCommunityStop(gui);
		DrawCommunityCard(gui);

		if (_multiplayer)
		{
			return;
		}

		UiText.Paragraph(gui, current.Description, Color.Style.Text.Muted);

		if (registry.Setup.RandomPlaylist)
		{
			return;
		}

		DrawSetupPlaylist(gui, registry.Setup);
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

	/// <summary>The card that opens the setup on the Community Medal Hunt. It is lit while that hunt is chosen.</summary>
	private void DrawCommunityCard(ImGui gui)
	{
		ImRect rect = UiMetrics.CardRow(gui, ModeCardHeight(gui));

		if (!UiWidgets.ModeCard(gui, rect, (square, colour) => UiIcons.Draw(gui, square, UiIcon.People, colour),
			    "Community Medal Hunt", "The whole lobby hunts together.", Color.Style.Action.Skip, _multiplayer))
		{
			return;
		}

		_multiplayer = true;
		Customizing = true;
	}

	/// <summary>Steps 2 to 5 of the Community Hunt: the levels, the medal, the clock and when the next level comes.</summary>
	private void DrawCommunity(ImGui gui, CommunitySettings settings)
	{
		Step(gui, 2, "LEVELS");
		settings.RandomPlaylist = UiFields.Choice(gui, "Levels", settings.RandomPlaylist, _yesNo,
			random => random ? "Random" : "Playlist");
		DrawCommunityPlaylist(gui, settings);

		Step(gui, 3, "MEDAL");
		DrawGoals(gui, settings);

		Step(gui, 4, "TIME LIMIT");
		settings.DurationMinutes = UiFields.Number(gui, "Duration (minutes)", settings.DurationMinutes, 5, 5, 240);

		Step(gui, 5, "NEXT LEVEL");
		DrawAdvances(gui, settings);
		DrawAdvanceValue(gui, settings);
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
			ImRect row = UiMetrics.CardRow(gui, ModeCardHeight(gui));

			DrawGoalRow(gui, settings, row, _goals.Skip(first).Take(_modeColumns).ToList());
		}
	}

	private void DrawGoalRow(ImGui gui, CommunitySettings settings, ImRect row, List<HuntMedal> medals)
	{
		for (int column = 0; column < medals.Count; column++)
		{
			DrawGoalCard(gui, settings, UiWidgets.CardColumn(gui, row, column, _modeColumns), medals[column]);
		}
	}

	private static void DrawAdvances(ImGui gui, CommunitySettings settings)
	{
		ImRect row = UiMetrics.CardRow(gui, ModeCardHeight(gui));

		DrawAdvanceCard(gui, settings, UiWidgets.CardColumn(gui, row, 0, 3), LevelAdvance.SnipeWindow, UiIcon.Stopwatch,
			"Snipe Window", "The first medal starts a countdown.");
		DrawAdvanceCard(gui, settings, UiWidgets.CardColumn(gui, row, 1, 3), LevelAdvance.FixedTimer, UiIcon.Hourglass,
			"Fixed Timer", "Every level runs as long.");
		DrawAdvanceCard(gui, settings, UiWidgets.CardColumn(gui, row, 2, 3), LevelAdvance.Quota, UiIcon.People, "Quota",
			"Enough of the lobby has it.");
	}

	/// <summary>A preset's card. It is lit while the setup plays by its rules.</summary>
	private void DrawPresetCard(ImGui gui, GamemodeRegistry registry, Gamemode current, ImRect rect, Gamemode preset)
	{
		if (!UiWidgets.ModeCard(gui, rect, (square, colour) => DrawModeSymbol(gui, square, colour, preset),
			    preset.DisplayName, preset.Tagline, GroupAccent(registry, registry.GroupOf(preset)),
			    !_multiplayer && ReferenceEquals(preset, current)))
		{
			return;
		}

		_multiplayer = false;
		registry.Pick(preset);
	}

	/// <summary>The setups the player saved, as cards that load them. Nothing while none is saved.</summary>
	private void DrawSavedCards(ImGui gui, GamemodeRegistry registry)
	{
		IReadOnlyList<SavedGamemode> saved = Plugin.Instance.Services.SavedGamemodes.All;

		if (saved.Count == 0)
		{
			return;
		}

		string code = registry.CodeOf(registry.Setup);

		Section(gui, "YOUR GAMEMODES");
		DrawGrid(gui, saved, ModeCardHeight(gui), (rect, gamemode) => DrawSavedCard(gui, registry, code, rect, gamemode));
	}

	/// <summary>A saved setup's card, its code under its name. It is lit while the setup plays by its rules.</summary>
	private void DrawSavedCard(ImGui gui, GamemodeRegistry registry, string code, ImRect rect, SavedGamemode gamemode)
	{
		if (!UiWidgets.ModeCard(gui, rect, (square, colour) => UiIcons.Draw(gui, square, UiIcon.Sliders, colour),
			    gamemode.Name, gamemode.Code, Color.Style.Action.Skip, !_multiplayer && gamemode.Code == code))
		{
			return;
		}

		_multiplayer = false;
		Load(registry, gamemode);
	}

	/// <summary>The card that opens the setup. It is lit while the setup matches no preset and no saved setup.</summary>
	private void DrawCustomCard(ImGui gui, GamemodeRegistry registry, Gamemode current)
	{
		ImRect rect = UiMetrics.CardRow(gui, ModeCardHeight(gui));
		string code = registry.CodeOf(registry.Setup);
		bool saved = Plugin.Instance.Services.SavedGamemodes.All.Any(gamemode => gamemode.Code == code);
		bool custom = !_multiplayer && !saved && !registry.All.Contains(current);

		if (!UiWidgets.ModeCard(gui, rect, (square, colour) => UiIcons.Draw(gui, square, UiIcon.Sliders, colour),
			    "Create Your Own", "Set every rule, then share it as a code.", Color.Style.Action.Skip, custom))
		{
			return;
		}

		_multiplayer = false;
		Customizing = true;
	}

	/// <summary>The main hunt wears the author purple, every other group the one accent of the page.</summary>
	private static Color32 GroupAccent(GamemodeRegistry registry, GamemodeGroup group)
	{
		return ReferenceEquals(group, registry.Groups[0]) ? Color.Zeepkist.Medal.Author : Color.Style.Action.Skip;
	}

	/// <summary>
	///     The mode's icon. A mode without one shows the game's first coin when it drives a playlist, its second when
	///     its levels have no record yet, the cherry red medal when every target buys time, and the medal it hunts
	///     otherwise.
	/// </summary>
	private static void DrawModeSymbol(ImGui gui, ImRect square, Color32 colour, Gamemode mode)
	{
		if (mode.Icon != UiIcon.None)
		{
			UiIcons.Draw(gui, square, mode.Icon, colour);
			return;
		}

		MedalArt medals = Plugin.Instance.Services.Medals;
		RunSettings settings = mode.CreateSettings();

		if (!settings.RandomPlaylist)
		{
			UiWidgets.Medal(gui, square, medals.Coin1, colour);
			return;
		}

		if (settings.Pool == LevelPool.NoRecords)
		{
			UiWidgets.Medal(gui, square, medals.Coin, colour);
			return;
		}

		if (settings.TargetBonusMs > 0)
		{
			UiWidgets.Medal(gui, square, Plugin.Instance.Services.SurvivalMedal.Texture, colour);
			return;
		}

		UiWidgets.Medal(gui, square, medals.Of(settings.Goal), colour);
	}

	/// <summary>
	///     The setup: the preset it starts from, its name and code on top, then one numbered step under the other, each
	///     behind a line. Any change makes it custom, unless it lands on the rules of another preset. Multiplayer has
	///     steps of its own and no code.
	/// </summary>
	private void DrawSetup(ImGui gui, GamemodeRegistry registry)
	{
		DrawBackToPresets(gui);
		Section(gui, "SETUP");

		if (_multiplayer)
		{
			DrawPlayers(gui);
			DrawCommunity(gui, Plugin.Instance.Services.Community);
			return;
		}

		RunSettings setup = registry.Setup;

		DrawPresetList(gui, registry);
		DrawCode(gui, registry);
		DrawCodeInput(gui, registry);
		UiText.Paragraph(gui, registry.Current().Description, Color.Style.Text.Muted);
		DrawPlayers(gui);
		DrawLevels(gui, setup);
		DrawMedals(gui, setup);
		DrawTimeLimit(gui, setup);
		DrawEnd(gui, setup);
		DrawSaving(gui, registry);
	}

	/// <summary>A name and Save, then every saved setup as a row to load or delete it.</summary>
	private void DrawSaving(ImGui gui, GamemodeRegistry registry)
	{
		Section(gui, "YOUR GAMEMODES");

		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect label = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect rest);
		ImRect field = rest.TakeLeft(rest.W * 0.6f, gui.Style.Layout.InnerSpacing, out ImRect button);

		UiText.Left(gui, "Save as", Color.Style.Text.Muted, label);
		gui.TextEdit(ref _saveName, field, false);

		if (UiWidgets.IconButton(gui, button, UiIcon.Check, "Save", Color.Style.Action.Resume))
		{
			SaveSetup(registry);
		}

		foreach (SavedGamemode gamemode in Plugin.Instance.Services.SavedGamemodes.All.ToList())
		{
			DrawSavedRow(gui, registry, gamemode);
		}
	}

	private void SaveSetup(GamemodeRegistry registry)
	{
		string name = _saveName.Trim();

		if (name.Length == 0)
		{
			FrogNotification.Error("Give your gamemode a name first");
			return;
		}

		Plugin.Instance.Services.SavedGamemodes.Save(name, registry.CodeOf(registry.Setup));
		FrogNotification.Success($"Saved as {name}");
	}

	/// <summary>A saved setup: its name and code to load it, and a button that deletes it.</summary>
	private void DrawSavedRow(ImGui gui, GamemodeRegistry registry, SavedGamemode gamemode)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect load = row.TakeLeft(row.W * 0.75f, gui.Style.Layout.InnerSpacing, out ImRect delete);

		if (UiWidgets.IconButton(gui, load, UiIcon.Sliders, $"{gamemode.Name} - {gamemode.Code}",
			    Color.Style.Action.Skip))
		{
			Load(registry, gamemode);
		}

		if (!UiWidgets.IconButton(gui, delete, UiIcon.Stop, "Delete", Color.Style.Action.Stop))
		{
			return;
		}

		Plugin.Instance.Services.SavedGamemodes.Delete(gamemode);
		FrogNotification.Success($"Deleted {gamemode.Name}");
	}

	/// <summary>Puts a saved setup's rules into the setup. A code saved by an older version may no longer read.</summary>
	private void Load(GamemodeRegistry registry, SavedGamemode gamemode)
	{
		RunSettings rules = registry.ParseCode(gamemode.Code);

		if (rules == null)
		{
			FrogNotification.Error($"{gamemode.Name} is no rule code any more");
			return;
		}

		registry.Use(rules);
		_saveName = gamemode.Name;
		FrogNotification.Success($"Rules in use: {gamemode.Name}");
	}

	/// <summary>The way back to the cards, here too because the small menu has no Back of its own.</summary>
	private void DrawBackToPresets(ImGui gui)
	{
		if (!UiWidgets.IconButton(gui, UiMetrics.ButtonRow(gui), UiIcon.Back, "Back to Presets",
			    Color.Style.Action.Restart))
		{
			return;
		}

		Customizing = false;
	}

	/// <summary>The preset the setup starts from, as a button that lists every preset under it to pick another.</summary>
	private void DrawPresetList(ImGui gui, GamemodeRegistry registry)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect label = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect value);

		UiText.Left(gui, "Preset", Color.Style.Text.Muted, label);

		if (UiWidgets.IconButton(gui, value, UiIcon.Sliders, registry.Selected.DisplayName, Color.Style.Action.Skip))
		{
			_presetListOpen = !_presetListOpen;
		}

		if (!_presetListOpen)
		{
			return;
		}

		DrawGrid(gui, registry.All, UiMetrics.ButtonHeight(gui),
			(rect, preset) => DrawPresetOption(gui, registry, rect, preset));
	}

	private void DrawPresetOption(ImGui gui, GamemodeRegistry registry, ImRect rect, Gamemode preset)
	{
		if (!UiWidgets.Button(gui, rect, preset.DisplayName))
		{
			return;
		}

		registry.Pick(preset);
		_presetListOpen = false;
	}

	/// <summary>The setup's name: a preset's checked in its group's color, a custom setup's gray.</summary>
	private static void DrawCode(ImGui gui, GamemodeRegistry registry)
	{
		Gamemode mode = registry.Current();
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect icon = row.TakeLeft(row.H, gui.Style.Layout.InnerSpacing, out ImRect name);

		if (!registry.All.Contains(mode))
		{
			UiIcons.Draw(gui, icon, UiIcon.Sliders, Color.Style.Text.Muted);
			UiText.Left(gui, mode.DisplayName, Color.Style.Text.Muted, name);
			return;
		}

		UiIcons.Draw(gui, icon, UiIcon.Check, GroupAccent(registry, registry.GroupOf(mode)));
		UiText.Left(gui, mode.DisplayName, Color.Style.Text.Strong, name);
	}

	/// <summary>
	///     The code field: it holds the setup's code with a check after it, until the player types over it. Next to it
	///     the buttons that use and copy a code, under it the codes the typed one can grow into.
	/// </summary>
	private void DrawCodeInput(ImGui gui, GamemodeRegistry registry)
	{
		string code = registry.CodeOf(registry.Setup);

		FillCode(code);

		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect field = row.TakeLeft(row.W * 0.5f, gui.Style.Layout.InnerSpacing, out ImRect rest);
		ImRect mark = rest.TakeLeft(rest.H, gui.Style.Layout.InnerSpacing, out ImRect buttons);

		gui.TextEdit(ref _typedCode, field, false);
		DrawCodeMark(gui, mark, code);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, buttons, 0, 2), UiIcon.Sliders, "Use Code",
			    Color.Style.Action.Resume))
		{
			UseCode(registry);
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, buttons, 1, 2), UiIcon.Playlist, "Copy Code",
			    Color.Style.Action.Skip))
		{
			GUIUtility.systemCopyBuffer = code;
			FrogNotification.Success($"Rule code {code} copied");
		}

		DrawCompletions(gui, registry);
		DrawCodeError(gui);
	}

	private void FillCode(string code)
	{
		if (code == _shownCode)
		{
			return;
		}

		_typedCode = code;
		_shownCode = code;
	}

	/// <summary>A check while the field holds the code of the setup.</summary>
	private void DrawCodeMark(ImGui gui, ImRect mark, string code)
	{
		string typed = new(_typedCode.Where(char.IsLetter).ToArray());

		if (!string.Equals(typed, code, StringComparison.OrdinalIgnoreCase))
		{
			return;
		}

		UiIcons.Draw(gui, mark, UiIcon.Check, Color.Style.Status.Good);
	}

	/// <summary>
	///     What the typed code can grow into, as buttons that put it into the field: the preset codes it starts, then
	///     the words that can come next.
	/// </summary>
	private void DrawCompletions(ImGui gui, GamemodeRegistry registry)
	{
		List<string> presets = registry.PresetCompletions(_typedCode, _modeColumns);
		List<string> words = RuleCode.Completions(_typedCode, _modeColumns - presets.Count);

		if (presets.Count + words.Count == 0)
		{
			return;
		}

		ImRect row = UiMetrics.ButtonRow(gui);

		for (int column = 0; column < presets.Count; column++)
		{
			DrawCompletion(gui, UiWidgets.Column(gui, row, column, _modeColumns), presets[column], presets[column]);
		}

		for (int column = 0; column < words.Count; column++)
		{
			DrawCompletion(gui, UiWidgets.Column(gui, row, presets.Count + column, _modeColumns), words[column],
				Regex.Match(words[column], "[A-Z][a-z]*$").Value);
		}
	}

	private void DrawCompletion(ImGui gui, ImRect rect, string completion, string label)
	{
		if (!UiWidgets.Button(gui, rect, label))
		{
			return;
		}

		_typedCode = completion;
	}

	private void DrawCodeError(ImGui gui)
	{
		if (_codeError == null)
		{
			return;
		}

		UiText.Paragraph(gui, _codeError, Color.Style.Status.Bad);
	}

	private void UseCode(GamemodeRegistry registry)
	{
		RunSettings rules = registry.ParseCode(_typedCode);

		if (rules == null)
		{
			_codeError = $"'{_typedCode}' is no rule code. A code is a preset's name, like AuthorTimeHuntClassic, or "
			             + "five words.";
			FrogNotification.Error("That is no rule code");
			return;
		}

		registry.Use(rules);
		_typedCode = registry.CodeOf(registry.Setup);
		_shownCode = _typedCode;
		_codeError = null;
		FrogNotification.Success($"Rules in use: {registry.Current().DisplayName}");
	}

	/// <summary>Step 1: a hunt of your own, or the Community Medal Hunt for the lobby you host.</summary>
	private void DrawPlayers(ImGui gui)
	{
		Step(gui, 1, "PLAYERS");
		_multiplayer = UiFields.Choice(gui, "Players", _multiplayer, _players,
			multiplayer => multiplayer ? "Multiplayer" : "Singleplayer");
		Note(gui, PlayersNote());
		DrawCommunityStop(gui);
	}

	private string PlayersNote()
	{
		if (!_multiplayer)
		{
			return "A hunt of your own, in a private lobby.";
		}

		return "The lobby you host hunts together, open to anyone. Every medal anyone takes counts for the team; the "
		       + "player with the most wins. Only you need the mod: everyone else follows it on the server message, the "
		       + "leaderboard and the chat.";
	}

	/// <summary>Step 2: random levels from a pool, or a playlist in its order and what it does once it is through.</summary>
	private void DrawLevels(ImGui gui, RunSettings setup)
	{
		Step(gui, 2, "LEVELS");
		setup.RandomPlaylist = UiFields.Choice(gui, "Levels", setup.RandomPlaylist, _yesNo,
			random => random ? "Random" : "Playlist");

		if (!setup.RandomPlaylist)
		{
			DrawSetupPlaylist(gui, setup);
			setup.PlaylistEnd = UiFields.Choice(gui, "When it is through", setup.PlaylistEnd, _playlistEnds,
				PlaylistEndName);
			Note(gui, GamemodeRules.PlaylistThrough(setup));
			return;
		}

		setup.Pool = UiFields.Choice(gui, "Pool", setup.Pool, _pools, PoolName);
		Note(gui, GamemodeRules.Levels(setup));
		setup.RejectDuplicateLevels = !UiFields.Choice(gui, "Repeats", !setup.RejectDuplicateLevels, _yesNo,
			allowed => allowed ? "Allowed" : "Never");
	}

	/// <summary>Step 3: the medal that takes a level, whether a tie with it is enough, and the free skips.</summary>
	private static void DrawMedals(ImGui gui, RunSettings setup)
	{
		Step(gui, 3, "MEDALS");
		setup.Goal = UiFields.Choice(gui, "Medal", setup.Goal, RunSettings.Ladder, MedalChoiceName);
		Note(gui, GamemodeRules.Goal(setup));
		setup.TiesCount = UiFields.Choice(gui, "Ties", setup.TiesCount, _yesNo,
			count => count ? "Count" : "Don't count");
		Note(gui, GamemodeRules.Ties(setup) ?? "A time equal to the target takes it too.");
		DrawFreeSkips(gui, setup);
	}

	/// <summary>The medal under the target that skips for free, and the free skips the hunt starts with.</summary>
	private static void DrawFreeSkips(ImGui gui, RunSettings setup)
	{
		if (!setup.Timed)
		{
			Note(gui, "Without a time limit, no skip costs anything, so there are no free skips.");
			return;
		}

		int goal = RunSettings.LadderIndex(setup.Goal);
		List<int> steps = Enumerable.Range(0, RunSettings.Ladder.Length - goal).ToList();

		setup.SkipStep = UiFields.Choice(gui, "Free skip medal", RunSettings.LadderIndex(setup.SkipMedal) - goal,
			steps, step => step == 0 ? "None" : MedalChoiceName(RunSettings.Ladder[goal + step]));
		setup.FreeSkips = UiFields.Steps(gui, "Initial free skips", setup.FreeSkips, RuleCode.FreeSkipCounts);

		foreach (string rule in GamemodeRules.Skips(setup))
		{
			Note(gui, rule);
		}
	}

	/// <summary>Step 4: the time limit, what a skip costs and what a medal puts back. Switched on, it starts at the hour.</summary>
	private static void DrawTimeLimit(ImGui gui, RunSettings setup)
	{
		Step(gui, 4, "TIME LIMIT");
		DrawClock(gui, setup);
		Note(gui, GamemodeRules.Clock(setup));

		if (!setup.Timed)
		{
			return;
		}

		gui.BeginIndent();
		setup.DurationMs = UiFields.Steps(gui, "Start (minutes)", setup.DurationMs / 60000, RuleCode.ClockMinutes)
		                   * 60000;
		setup.Overtime = UiFields.Choice(gui, "Overtime", setup.Overtime, _yesNo, OnOffName);
		Note(gui, GamemodeRules.ClockEnd(setup));
		setup.PenaltyTimeMs = UiFields.Steps(gui, "Skip penalty (seconds)", setup.PenaltyTimeMs / 1000,
			RuleCode.PenaltySeconds) * 1000;
		DrawTimeGain(gui, setup);
		gui.EndIndent();
	}

	/// <summary>Step 5: whether a count of medals or of levels ends the hunt.</summary>
	private static void DrawEnd(ImGui gui, RunSettings setup)
	{
		Step(gui, 5, "END");
		DrawEndAfter(gui, setup);
		Note(gui, GamemodeRules.EndAfter(setup) ?? "No count ends the hunt.");
	}

	/// <summary>Never, or after a count of medals or of levels. Only one of the two counts is ever set.</summary>
	private static void DrawEndAfter(ImGui gui, RunSettings setup)
	{
		HuntEnd end = UiFields.Choice(gui, "Ends after", EndOf(setup), _huntEnds, hunt => hunt.ToString());

		switch (end)
		{
			case HuntEnd.Medals:
				setup.EndLevels = 0;
				setup.EndTargets = EndCount(gui, "Medals", setup.EndTargets);
				break;
			case HuntEnd.Levels:
				setup.EndTargets = 0;
				setup.EndLevels = EndCount(gui, "Levels", setup.EndLevels);
				break;
			default:
				setup.EndTargets = 0;
				setup.EndLevels = 0;
				break;
		}
	}

	private static HuntEnd EndOf(RunSettings setup)
	{
		if (setup.EndTargets > 0)
		{
			return HuntEnd.Medals;
		}

		return setup.EndLevels > 0 ? HuntEnd.Levels : HuntEnd.Never;
	}

	/// <summary>A count past 0. Switching to it starts at the smallest.</summary>
	private static int EndCount(ImGui gui, string label, int count)
	{
		return UiFields.Steps(gui, label, Math.Max(count, _endCounts[0]), _endCounts);
	}

	/// <summary>The time a medal puts back on the clock, the medal that earns it, and how full the clock may get.</summary>
	private static void DrawTimeGain(ImGui gui, RunSettings setup)
	{
		setup.TargetBonusMs = UiFields.Steps(gui, "Time gain (seconds)", setup.TargetBonusMs / 1000,
			RuleCode.BonusSeconds) * 1000;

		if (setup.TargetBonusMs <= 0)
		{
			return;
		}

		setup.BonusMedal = UiFields.Choice(gui, "Gained by", setup.BonusMedal, RunSettings.Ladder, MedalChoiceName);

		int start = setup.DurationMs / 60000;
		int cap = UiFields.Steps(gui, "Max clock (minutes)", setup.ClockCapMs / 60000, CapSteps(start),
			"0 = no cap");

		setup.ClockCapMs = cap <= 0 ? 0 : Math.Max(cap, start) * 60000;
		Note(gui, GamemodeRules.Bonus(setup));
	}

	/// <summary>No cap, then every clock step from the start up.</summary>
	private static List<int> CapSteps(int start)
	{
		return [0, .. RuleCode.ClockMinutes.Where(minutes => minutes >= start)];
	}

	/// <summary>A muted line under a row that says what it does.</summary>
	private static void Note(ImGui gui, string text)
	{
		UiText.Paragraph(gui, text, Color.Style.Text.Muted);
	}

	/// <summary>A line, then the step's number and title, so every step reads as its own block.</summary>
	private static void Step(ImGui gui, int number, string title)
	{
		gui.AddSpacing(UiMetrics.Gap(gui));
		UiWidgets.Rule(gui);
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), $"{number}  {title}");
	}

	/// <summary>A gap, then the section's title, so the section does not run into the one above it.</summary>
	private static void Section(ImGui gui, string title)
	{
		gui.AddSpacing(UiMetrics.Gap(gui));
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), title);
	}

	private static string MedalChoiceName(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "WR",
			HuntMedal.Author => "AT",
			HuntMedal.AnyTime => "Any",
			_ => RunSettings.NameOf(medal)
		};
	}

	private static string OnOffName(bool on)
	{
		return on ? "On" : "Off";
	}

	private static string PlaylistEndName(PlaylistEnd end)
	{
		return end switch
		{
			PlaylistEnd.StartOver => "Start over",
			PlaylistEnd.Missed => "Missed ones again",
			_ => "Hunt ends"
		};
	}

	private static string PoolName(LevelPool pool)
	{
		return pool switch
		{
			LevelPool.NoRecords => "Uncharted",
			LevelPool.UnbeatenAuthor => "Unbeaten",
			LevelPool.WithMedals => "With medals",
			_ => "Any"
		};
	}

	/// <summary>Cards in rows of as many as the page has columns, each drawn by <paramref name="card" />.</summary>
	private void DrawGrid<T>(ImGui gui, IReadOnlyList<T> items, float height, Action<ImRect, T> card)
	{
		for (int first = 0; first < items.Count; first += _modeColumns)
		{
			ImRect row = UiMetrics.CardRow(gui, height);

			DrawGridRow(gui, row, items.Skip(first).Take(_modeColumns).ToList(), card);
		}
	}

	private void DrawGridRow<T>(ImGui gui, ImRect row, List<T> items, Action<ImRect, T> card)
	{
		for (int column = 0; column < items.Count; column++)
		{
			card(UiWidgets.CardColumn(gui, row, column, _modeColumns), items[column]);
		}
	}

	private void DrawSetupPlaylist(ImGui gui, RunSettings setup)
	{
		ApplyPlaylist(setup);
		DrawPlaylistButton(gui, _appliedPlaylist);
	}

	private void ApplyPlaylist(RunSettings setup)
	{
		PlaylistSaveJSON picked = _playlists.Picked();

		if (picked == null || ReferenceEquals(picked, _appliedPlaylist))
		{
			return;
		}

		_appliedPlaylist = picked;
		setup.Playlist = [.. picked.levels];
		setup.PlaylistName = picked.name;
	}

	/// <summary>A time limit switched on starts at the hour, with the Author Time Hunt's penalty.</summary>
	private static void DrawClock(ImGui gui, RunSettings setup)
	{
		bool clock = UiFields.Choice(gui, "Time limit", setup.Timed, _yesNo, OnOffName);

		if (clock == setup.Timed)
		{
			return;
		}

		setup.DurationMs = clock ? _clockStartMs : 0;
		setup.PenaltyTimeMs = clock ? _clockPenaltyMs : 0;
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
