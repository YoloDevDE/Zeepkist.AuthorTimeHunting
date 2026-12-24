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
using AuthorTimeHunting.UI.Views;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.UI.Screens;

/// <summary>
///     The Play page both ATH menus share: a run left behind to resume or stop, the gamemodes in columns beside the
///     card that describes them, the setup the player makes their own, the playlist picker, and the button that starts the hunt.
/// </summary>
public class PlayPage
{
	/// <summary>How tall a setup card is, in button heights. Tall enough for its name and a tagline.</summary>
	private const float _modeCardRows = 2.2f;

	/// <summary>How tall a row of the category and mode columns is, in rows.</summary>
	private const float _menuRowRows = 1.6f;

	/// <summary>How much of the page's width the categories take, and the modes beside them. The card has the rest.</summary>
	private const float _categoryShare = 0.26f;

	private const float _modeShare = 0.3f;

	private const string _customKey = "custom";

	private const string _savedKey = "saved";

	private const string _customDescription =
		"Set every rule yourself: players, levels, medals, the clock and when the hunt ends. Then save it, or share it "
		+ "as a code.";

	/// <summary>How tall Start Hunt is, in button heights. Tall enough for its word and why it is gray.</summary>
	private const float _startRows = 1.8f;

	private const int _clockStartMs = 3600000;

	private const int _clockPenaltyMs = 300000;

	/// <summary>The level pools step 4 offers, in the order of their cards.</summary>
	private static readonly LevelPool[] _pools =
		[LevelPool.Any, LevelPool.UnbeatenAuthor, LevelPool.NoRecords, LevelPool.WithMedals];

	/// <summary>What a playlist does once it is through, in the order of their cards.</summary>
	private static readonly PlaylistEnd[] _playlistEnds = [PlaylistEnd.EndHunt, PlaylistEnd.StartOver, PlaylistEnd.Missed];

	/// <summary>The two answers of a yes or no row, yes first.</summary>
	private static readonly bool[] _yesNo = [true, false];

	/// <summary>Whether the hunt is for the whole lobby: Singleplayer first, then Multiplayer.</summary>
	private static readonly bool[] _players = [false, true];

	private static readonly LobbyKind[] _lobbyKinds = [LobbyKind.Public, LobbyKind.Private];

	private static readonly MultiplayerMode[] _multiplayerModes = [MultiplayerMode.LobbyHunt, MultiplayerMode.Free4All];

	private static readonly PointTable[] _pointTables = [PointTable.Fixed, PointTable.ByCount];

	/// <summary>The modes whose card shows the mod's official picture: the hunt as the picture shows it.</summary>
	private static readonly string[] _officialPictureModes = ["normal", "classic"];

	private static readonly HuntEnd[] _huntEnds = [HuntEnd.Never, HuntEnd.Medals, HuntEnd.Levels];

	/// <summary>The counts that can end a hunt, without the 0 that means never.</summary>
	private static readonly int[] _endCounts = RuleCode.EndCounts.Where(count => count > 0).ToArray();

	/// <summary>The cards side by side across the whole page.</summary>
	private readonly int _modeColumns;

	private readonly PlaylistPicker _playlists = new();

	/// <summary>The saved playlist last put into the setup, so it is copied in once, not every frame.</summary>
	private PlaylistSaveJSON _appliedPlaylist;

	/// <summary>The category whose modes the second column lists: a group's id, saved or custom. Null until drawn.</summary>
	private string _category;

	/// <summary>Why the code typed last was not used, or null.</summary>
	private string _codeError;

	/// <summary>Where the mode column sat last frame, so B knows the focus was on a mode.</summary>
	private ImRect _modeColumn;

	/// <summary>Whether the setup lists every preset under the one it starts from.</summary>
	private bool _presetListOpen;

	/// <summary>B left the modes: the next frame puts the focus back on the selected category.</summary>
	private bool _refocusCategory;

	/// <summary>A on a category: the next frame puts the focus on its first mode.</summary>
	private bool _refocusMode;

	/// <summary>The name the setup is saved under: what the player typed, or the saved setup loaded last.</summary>
	private string _saveName = "";

	/// <summary>The gamemode the detail card describes: the one under the pointer or the focus last.</summary>
	private ModeDetail _shown;

	/// <summary>The setup's code the field was last filled with, so a changed setup fills it again.</summary>
	private string _shownCode;

	/// <summary>A playlist mode was pressed, so the playlist picked next starts it.</summary>
	private bool _startAfterPick;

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

	/// <returns>True when a gamemode or Start Hunt was pressed and the hunt can start.</returns>
	public bool Draw(ImGui gui)
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;

		if (PickingPlaylist)
		{
			return DrawPlaylists(gui, registry.Setup);
		}

		DrawUnfinishedRun(gui);

		if (!Customizing)
		{
			return DrawPresets(gui, registry);
		}

		DrawSetup(gui, registry);

		return DrawStart(gui, registry.Setup);
	}

	/// <summary>Starts the setup: as a Community Medal Hunt, or as a singleplayer hunt.</summary>
	public void Start()
	{
		if (Plugin.Instance.Services.Gamemodes.Setup.Multiplayer)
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
			_startAfterPick = false;
			return;
		}

		Customizing = false;
	}

	/// <summary>The gamemodes, as a freshly opened page shows them.</summary>
	public void Reset()
	{
		PickingPlaylist = false;
		Customizing = false;
		_presetListOpen = false;
		_startAfterPick = false;
		_shown = null;
		_category = null;
		_refocusCategory = false;
		_refocusMode = false;
	}

	/// <summary>B with the focus on a mode: the focus goes back to its category. False when the focus was elsewhere.</summary>
	public bool StepBack()
	{
		if (CanGoBack || !UiFocus.FocusedIn(_modeColumn))
		{
			return false;
		}

		_refocusCategory = true;

		return true;
	}

	/// <summary>
	///     Why no hunt can start right now, whatever its levels, or null. A run left behind only holds back a hunt of
	///     your own.
	/// </summary>
	private static string RunBlocker(RunSettings setup)
	{
		ModServices services = Plugin.Instance.Services;

		if (services.SoloRun != null || StateMasterCommunityHunt.IsActive)
		{
			return "A hunt is already running.";
		}

		if (!setup.Multiplayer && services.Snapshots.Saved != null)
		{
			return "Resume or stop the run above first.";
		}

		return null;
	}

	/// <summary>Why the setup cannot start right now, or null when it can. A setup without random levels needs a playlist.</summary>
	private static string Blocker(RunSettings setup)
	{
		string blocker = RunBlocker(setup);

		if (blocker != null)
		{
			return blocker;
		}

		if (!setup.RandomPlaylist && setup.Playlist.Count == 0)
		{
			return "Pick a playlist first.";
		}

		return null;
	}

	/// <summary>True when the setup can start. When not, a notification says why.</summary>
	private static bool CanStart(RunSettings setup)
	{
		string blocker = Blocker(setup);

		if (blocker == null)
		{
			return true;
		}

		FrogNotification.Error(blocker);

		return false;
	}

	/// <summary>Start Hunt under the setup, gray with the reason while the setup cannot start.</summary>
	private static bool DrawStart(ImGui gui, RunSettings setup)
	{
		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect start = UiMetrics.CardRow(gui, UiMetrics.ButtonHeight(gui) * _startRows);
		string blocker = Blocker(setup);

		if (blocker != null)
		{
			UiWidgets.Card(gui, start, UiIcon.Play, "Start Hunt", blocker, Color.Style.Action.Resume, false);

			return false;
		}

		return UiWidgets.PrimaryCard(gui, start, UiIcon.Play, "Start Hunt", StartCaption(setup),
			Color.Style.Action.Resume);
	}

	/// <summary>
	///     The numbers the chosen level advance needs. A quota counts players or a share of the lobby, and may also have
	///     the most a level runs.
	/// </summary>
	private static void DrawAdvanceValue(ImGui gui, RunSettings settings)
	{
		switch (settings.Advance)
		{
			case LevelAdvance.SnipeWindow:
				settings.SnipeSeconds = UiFields.Steps(gui, "Snipe window (seconds)", settings.SnipeSeconds,
					RuleCode.SnipeSeconds, "0 = the first medal ends the level");
				break;
			case LevelAdvance.FixedTimer:
				settings.LevelMinutes = UiFields.Steps(gui, "Minutes per level", Math.Max(settings.LevelMinutes, 1),
					RuleCode.LevelMinutes);
				break;
			case LevelAdvance.Quota:
				DrawQuota(gui, settings);
				break;
		}
	}

	/// <summary>The quota as a number of players or as a share of the lobby - one of the two - and its time limit.</summary>
	private static void DrawQuota(ImGui gui, RunSettings settings)
	{
		DrawQuotaCount(gui, settings);
		settings.LevelMinutes = UiFields.Steps(gui, "At most (minutes per level)", settings.LevelMinutes,
			RuleCode.QuotaMinutes, "0 = no limit");
	}

	private static void DrawQuotaCount(ImGui gui, RunSettings settings)
	{
		bool players = UiFields.Choice(gui, "Quota counts", settings.QuotaPlayers > 0, _yesNo,
			counted => counted ? "Players" : "Percent");

		if (!players)
		{
			settings.QuotaPlayers = 0;
			settings.QuotaPercent = UiFields.Steps(gui, "Quota (% of the lobby)", settings.QuotaPercent,
				RuleCode.QuotaPercents);
			return;
		}

		settings.QuotaPlayers = UiFields.Steps(gui, "Players with the medal", Math.Max(settings.QuotaPlayers, 1),
			RuleCode.QuotaPlayers);
	}

	private static void DrawAdvanceCard(ImGui gui, RunSettings settings, ImRect rect, LevelAdvance advance,
		UiIcon icon, string title, string tagline)
	{
		if (!UiWidgets.ModeCard(gui, rect, (square, colour) => UiIcons.Draw(gui, square, icon, colour), title, tagline,
			    Color.Style.Action.Skip, settings.Advance == advance))
		{
			return;
		}

		settings.Advance = advance;
	}

	/// <summary>A run a quit or a lost connection left behind. No new hunt starts until it is resumed or stopped.</summary>
	private static void DrawUnfinishedRun(ImGui gui)
	{
		ModServices services = Plugin.Instance.Services;
		RunSnapshot saved = services.Snapshots.Saved;

		if (saved == null || services.SoloRun != null)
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

	private static string StartCaption(RunSettings setup)
	{
		Gamemode mode = Plugin.Instance.Services.Gamemodes.Current();

		if (setup.Multiplayer)
		{
			return $"Community Medal Hunt on {mode.DisplayName}: the whole lobby hunts together.";
		}

		return $"{mode.DisplayName}: {mode.Tagline}";
	}

	/// <returns>True when the playlist was picked for a pressed playlist mode, which then starts.</returns>
	private bool DrawPlaylists(ImGui gui, RunSettings setup)
	{
		DrawOrder(gui, setup);

		if (!_playlists.Draw(gui))
		{
			return false;
		}

		PickingPlaylist = false;

		if (!_startAfterPick)
		{
			return false;
		}

		_startAfterPick = false;
		ApplyPlaylist(setup);

		return CanStart(setup);
	}

	/// <summary>
	///     The gamemodes as a console game lists them: the categories in one column, the modes of the one under the
	///     pointer or the focus in the next, and the card that describes the mode under them beside.
	/// </summary>
	/// <returns>True when a pressed gamemode can start right away.</returns>
	private bool DrawPresets(ImGui gui, GamemodeRegistry registry)
	{
		List<(string Key, string Label, Color32 Accent)> categories = Categories(registry);
		float gap = UiMetrics.Gap(gui) * 2f;
		float row = gui.GetRowHeight() * _menuRowRows;
		ImRect area = gui.AddLayoutRect(gui.GetLayoutWidth(), Mathf.Max(gui.GetLayoutHeight(), row * categories.Count));
		ImRect categoryColumn = new(area.X, area.Y, area.W * _categoryShare, area.H);
		ImRect modeColumn = new(categoryColumn.Right + gap, area.Y, area.W * _modeShare, area.H);
		ImRect island = new(modeColumn.Right + gap, area.Y, area.Right - modeColumn.Right - gap, area.H);

		DrawCategories(gui, registry, categoryColumn, row, categories);

		bool start = DrawModes(gui, registry, new UiColumn(modeColumn, row));
		ModeDetail shown = Shown(gui, registry);

		_modeColumn = modeColumn;
		ModeDetailCard.Draw(gui, island, shown, shown.Settings == null ? null : RunBlocker(shown.Settings));

		return start;
	}

	/// <summary>Every group, then the player's saved setups while there are any, then the way into the setup.</summary>
	private static List<(string Key, string Label, Color32 Accent)> Categories(GamemodeRegistry registry)
	{
		List<(string Key, string Label, Color32 Accent)> categories =
			registry.Groups.Select(group => (group.Id, group.Name, GroupAccent(registry, group))).ToList();

		if (Plugin.Instance.Services.SavedGamemodes.All.Count > 0)
		{
			categories.Add((_savedKey, "Your Gamemodes", Color.Style.Action.Skip));
		}

		categories.Add((_customKey, "Create Your Own", Color.Style.Action.Skip));

		return categories;
	}

	/// <summary>The category picked last, else the group of the setup's preset, else the first group.</summary>
	private string Category(GamemodeRegistry registry)
	{
		if (_category != null)
		{
			return _category;
		}

		Gamemode current = registry.Current();

		_category = registry.All.Contains(current) ? registry.GroupOf(current).Id : registry.Groups[0].Id;

		return _category;
	}

	private void DrawCategories(ImGui gui, GamemodeRegistry registry, ImRect column, float row,
		List<(string Key, string Label, Color32 Accent)> categories)
	{
		UiColumn rows = new(column, row);

		foreach ((string key, string label, Color32 accent) in categories)
		{
			DrawCategory(gui, registry, column, rows.Row(1f), key, label, accent);
		}
	}

	/// <summary>
	///     A category. Under the pointer or the focus its modes show; A or right moves on to them, or opens the
	///     setup.
	/// </summary>
	private void DrawCategory(ImGui gui, GamemodeRegistry registry, ImRect column, ImRect rect, string key,
		string label, Color32 accent)
	{
		bool selected = Category(registry) == key;
		CardState state = UiWidgets.MenuRow(gui, rect, label, accent, selected, true);

		RefocusCategory(selected, column);

		if (state == CardState.Idle)
		{
			return;
		}

		Choose(gui, registry, key);

		if (state != CardState.Pressed)
		{
			return;
		}

		PressCategory(key);
	}

	/// <summary>
	///     The selected category is where a step left out of the modes lands, and where the focus goes back to when B
	///     asked for it.
	/// </summary>
	private void RefocusCategory(bool selected, ImRect column)
	{
		if (!selected)
		{
			return;
		}

		UiFocus.Entry(column);

		if (!_refocusCategory)
		{
			return;
		}

		_refocusCategory = false;
		UiFocus.FocusLast();
	}

	/// <summary>Puts the focus on the mode row just drawn, the first one, after A on its category.</summary>
	private void RefocusMode()
	{
		if (!_refocusMode)
		{
			return;
		}

		_refocusMode = false;
		UiFocus.FocusLast();
	}

	/// <summary>Picks a category, and the card describes it. None of its modes is lit until one is pointed at.</summary>
	private void Choose(ImGui gui, GamemodeRegistry registry, string key)
	{
		_category = key;
		Show(CategoryKey(key), () => CategoryDetail(gui, registry, key));
	}

	private void PressCategory(string key)
	{
		if (key == _customKey)
		{
			Customizing = true;

			return;
		}

		_refocusMode = true;
	}

	private static string CategoryKey(string key)
	{
		return $"category:{key}";
	}

	/// <summary>What the categories' card says: what the group's presets have in common, with its first one's symbol.</summary>
	private static ModeDetail CategoryDetail(ImGui gui, GamemodeRegistry registry, string key)
	{
		if (key == _customKey)
		{
			return new ModeDetail(CategoryKey(key), "Create Your Own", _customDescription, null, Color.Style.Action.Skip,
				SlidersSymbol(gui));
		}

		if (key == _savedKey)
		{
			return new ModeDetail(CategoryKey(key), "Your Gamemodes",
				"The setups you saved, each with its own rules. Point at one for its code.", null,
				Color.Style.Action.Skip, SlidersSymbol(gui));
		}

		GamemodeGroup group = registry.Groups.First(candidate => candidate.Id == key);
		Gamemode first = group.Variants[0];
		ModeDetail detail = new(CategoryKey(key), group.Name, group.Description, null, GroupAccent(registry, group),
			(square, colour) => DrawModeSymbol(gui, square, colour, first));

		detail.Picture = ReferenceEquals(group, registry.Groups[0]) ? Plugin.Instance.Services.Thumbnail.Texture : null;

		return detail;
	}

	/// <summary>The modes of the picked category, one row each.</summary>
	/// <returns>True when a pressed mode can start right away.</returns>
	private bool DrawModes(ImGui gui, GamemodeRegistry registry, UiColumn rows)
	{
		string category = Category(registry);

		if (category == _customKey)
		{
			DrawCustomRow(gui, rows.Row(1f));

			return false;
		}

		if (category == _savedKey)
		{
			return DrawSavedRows(gui, registry, rows);
		}

		bool start = false;

		foreach (Gamemode preset in registry.Groups.First(group => group.Id == category).Variants)
		{
			start = DrawPresetRow(gui, registry, rows.Row(1f), preset) || start;
		}

		return start;
	}

	/// <summary>The card the detail card describes: the one shown last, else the picked category.</summary>
	private ModeDetail Shown(ImGui gui, GamemodeRegistry registry)
	{
		if (_shown != null)
		{
			return _shown;
		}

		string category = Category(registry);

		_shown = CategoryDetail(gui, registry, category);

		return _shown;
	}

	/// <summary>Puts the card under the pointer or the focus on the detail card, unless it is there already.</summary>
	private void Show(string key, Func<ModeDetail> detail)
	{
		if (_shown != null && _shown.Key == key)
		{
			return;
		}

		_shown = detail();
	}

	private bool IsShown(string key)
	{
		return _shown != null && _shown.Key == key;
	}

	private static ModeDetail PresetDetail(ImGui gui, GamemodeRegistry registry, Gamemode preset)
	{
		ModeDetail detail = new(preset.Id, preset.DisplayName, preset.Description, preset.CreateSettings(),
			GroupAccent(registry, registry.GroupOf(preset)),
			(square, colour) => DrawModeSymbol(gui, square, colour, preset));

		detail.Picture = _officialPictureModes.Contains(preset.Id) ? Plugin.Instance.Services.Thumbnail.Texture : null;

		return detail;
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

	private static string ModeName(MultiplayerMode mode)
	{
		return mode switch
		{
			MultiplayerMode.Free4All => "Free4All",
			_ => "Lobby Hunt"
		};
	}

	private static string ModeNote(MultiplayerMode mode)
	{
		return mode switch
		{
			MultiplayerMode.Free4All => "Every player for themselves: the medals of a level score by their times when "
			                            + "it ends, and the most points win.",
			_ => "The whole lobby is one team: one medal takes the level for everyone, and the end hands out titles."
		};
	}

	/// <summary>A Free4All's point table. A Lobby Hunt scores no points.</summary>
	private static void DrawPointTable(ImGui gui, RunSettings setup)
	{
		if (setup.Mode != MultiplayerMode.Free4All)
		{
			return;
		}

		setup.Points = UiFields.Choice(gui, "Points", setup.Points, _pointTables, PointTableName);
		Note(gui, PointTableNote(setup.Points));
	}

	private static string PointTableName(PointTable table)
	{
		return table switch
		{
			PointTable.ByCount => "By Count",
			_ => "Fixed"
		};
	}

	private static string PointTableNote(PointTable table)
	{
		return table switch
		{
			PointTable.ByCount => "The fastest medal scores as many points as the level has medals, each place after "
			                      + "one less: a win in a full lobby is worth more.",
			_ => "10, 8, 6, 5, 4, 3, 2 for the fastest seven medals, then 1 each: a win is always worth the same."
		};
	}

	private static string LobbyNote(LobbyKind kind)
	{
		return kind switch
		{
			LobbyKind.Private => "A lobby the hunt opens stays off the room list: players join by its room id.",
			_ => "A lobby the hunt opens shows on the room list."
		};
	}

	/// <summary>When the lobby moves on, as four cards. Manual leaves it to the skips.</summary>
	private static void DrawAdvances(ImGui gui, RunSettings settings)
	{
		ImRect row = UiMetrics.CardRow(gui, ModeCardHeight(gui));

		DrawAdvanceCard(gui, settings, UiWidgets.CardColumn(gui, row, 0, 4), LevelAdvance.SnipeWindow, UiIcon.Stopwatch,
			"Snipe Window", "The first medal starts a countdown.");
		DrawAdvanceCard(gui, settings, UiWidgets.CardColumn(gui, row, 1, 4), LevelAdvance.FixedTimer, UiIcon.Hourglass,
			"Fixed Timer", "Every level runs as long.");
		DrawAdvanceCard(gui, settings, UiWidgets.CardColumn(gui, row, 2, 4), LevelAdvance.Quota, UiIcon.People, "Quota",
			"Enough of the lobby has it.");
		DrawAdvanceCard(gui, settings, UiWidgets.CardColumn(gui, row, 3, 4), LevelAdvance.Manual, UiIcon.Skip, "Manual",
			"Only a skip moves on.");
	}

	/// <summary>A preset. Under the pointer or the focus the card shows it, a press starts it.</summary>
	/// <returns>True when it was pressed and can start right away.</returns>
	private bool DrawPresetRow(ImGui gui, GamemodeRegistry registry, ImRect rect, Gamemode preset)
	{
		CardState state = UiWidgets.MenuRow(gui, rect, preset.DisplayName,
			GroupAccent(registry, registry.GroupOf(preset)), IsShown(preset.Id), false);

		RefocusMode();

		if (state == CardState.Idle)
		{
			return false;
		}

		Show(preset.Id, () => PresetDetail(gui, registry, preset));

		if (state != CardState.Pressed)
		{
			return false;
		}

		registry.Pick(preset);

		return Play(registry.Setup);
	}

	private bool DrawSavedRows(ImGui gui, GamemodeRegistry registry, UiColumn rows)
	{
		bool start = false;

		foreach (SavedGamemode gamemode in Plugin.Instance.Services.SavedGamemodes.All)
		{
			start = DrawSavedRow(gui, registry, rows.Row(1f), gamemode) || start;
		}

		return start;
	}

	/// <summary>A saved setup. Under the pointer or the focus the card shows its code and rules, a press starts it.</summary>
	/// <returns>True when it was pressed and can start right away.</returns>
	private bool DrawSavedRow(ImGui gui, GamemodeRegistry registry, ImRect rect, SavedGamemode gamemode)
	{
		string key = SavedKey(gamemode);
		CardState state = UiWidgets.MenuRow(gui, rect, gamemode.Name, Color.Style.Action.Skip, IsShown(key), false);

		RefocusMode();

		if (state == CardState.Idle)
		{
			return false;
		}

		Show(key, () => SavedDetail(gui, registry, gamemode));

		if (state != CardState.Pressed || !Load(registry, gamemode))
		{
			return false;
		}

		return Play(registry.Setup);
	}

	/// <summary>The one row under Create Your Own, which opens the setup.</summary>
	private void DrawCustomRow(ImGui gui, ImRect rect)
	{
		CardState state = UiWidgets.MenuRow(gui, rect, "Open the Setup", Color.Style.Action.Skip, IsShown(_customKey),
			true);

		RefocusMode();

		if (state == CardState.Idle)
		{
			return;
		}

		Show(_customKey, () => CustomDetail(gui));

		if (state != CardState.Pressed)
		{
			return;
		}

		Customizing = true;
	}

	private static string SavedKey(SavedGamemode gamemode)
	{
		return $"{_savedKey}:{gamemode.Name}";
	}

	private static ModeDetail SavedDetail(ImGui gui, GamemodeRegistry registry, SavedGamemode gamemode)
	{
		return new ModeDetail(SavedKey(gamemode), gamemode.Name, $"Your own gamemode. Its code: {gamemode.Code}",
			registry.ParseCode(gamemode.Code), Color.Style.Action.Skip, SlidersSymbol(gui));
	}

	private static ModeDetail CustomDetail(ImGui gui)
	{
		return new ModeDetail(_customKey, "Create Your Own", _customDescription, null, Color.Style.Action.Skip,
			SlidersSymbol(gui));
	}

	/// <summary>The symbol of a setup of the player's own.</summary>
	private static Action<ImRect, Color32> SlidersSymbol(ImGui gui)
	{
		return (square, colour) => UiIcons.Draw(gui, square, UiIcon.Sliders, colour);
	}

	/// <summary>Starts the rules just picked, or first opens the playlists when they drive one.</summary>
	/// <returns>True when the hunt can start right away.</returns>
	private bool Play(RunSettings setup)
	{
		if (setup.RandomPlaylist || RunBlocker(setup) != null)
		{
			return CanStart(setup);
		}

		_playlists.Open();
		PickingPlaylist = true;
		_startAfterPick = true;

		return false;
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
	///     behind a line. Any change makes it custom, unless it lands on the rules of another preset. Multiplayer plays
	///     by the same steps.
	/// </summary>
	private void DrawSetup(ImGui gui, GamemodeRegistry registry)
	{
		DrawBackToPresets(gui);
		Section(gui, "SETUP");

		RunSettings setup = registry.Setup;

		DrawPresetList(gui, registry);
		DrawCode(gui, registry);
		DrawCodeInput(gui, registry);
		UiText.Paragraph(gui, registry.Current().Description, Color.Style.Text.Muted);
		DrawPlayers(gui, setup);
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

	/// <summary>
	///     Puts a saved setup's rules into the setup. A code saved by an older version may no longer read.
	/// </summary>
	/// <returns>True when the rules are in use.</returns>
	private bool Load(GamemodeRegistry registry, SavedGamemode gamemode)
	{
		RunSettings rules = registry.ParseCode(gamemode.Code);

		if (rules == null)
		{
			FrogNotification.Error($"{gamemode.Name} is no rule code any more");
			return false;
		}

		registry.Use(rules);
		_saveName = gamemode.Name;
		FrogNotification.Success($"Rules in use: {gamemode.Name}");

		return true;
	}

	/// <summary>The way back to the cards, here too because the small menu has no Back of its own.</summary>
	private void DrawBackToPresets(ImGui gui)
	{
		if (!UiWidgets.Back(gui))
		{
			return;
		}

		Customizing = false;
	}

	/// <summary>The preset the setup starts from, as a button that opens every preset under it, by group.</summary>
	private void DrawPresetList(ImGui gui, GamemodeRegistry registry)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect label = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect value);

		UiText.Left(gui, "Preset", Color.Style.Text.Muted, label);

		if (UiWidgets.IconButton(gui, value, UiIcon.Sliders, registry.Selected.DisplayName, Color.Style.Action.Skip))
		{
			TogglePresetList();
		}

		if (!_presetListOpen)
		{
			return;
		}

		gui.BeginIndent();

		foreach (GamemodeGroup group in registry.Groups)
		{
			DrawPresetGroup(gui, registry, group);
		}

		gui.EndIndent();
	}

	/// <summary>An opened list takes the focus, so the controller lands on its first preset.</summary>
	private void TogglePresetList()
	{
		_presetListOpen = !_presetListOpen;

		if (!_presetListOpen)
		{
			return;
		}

		UiFocus.FocusNext();
	}

	/// <summary>A group's name over its presets. Picking one closes the list.</summary>
	private void DrawPresetGroup(ImGui gui, GamemodeRegistry registry, GamemodeGroup group)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), group.Name);

		if (!DrawGrid(gui, group.Variants, UiMetrics.ButtonHeight(gui), _modeColumns,
			    (rect, preset) => DrawPresetOption(gui, registry, rect, preset)))
		{
			return;
		}

		_presetListOpen = false;
	}

	/// <summary>The preset in use is checked in its group's color, the others are gray.</summary>
	/// <returns>True when this preset was picked.</returns>
	private static bool DrawPresetOption(ImGui gui, GamemodeRegistry registry, ImRect rect, Gamemode preset)
	{
		bool selected = preset == registry.Selected;
		Color32 accent = selected ? GroupAccent(registry, registry.GroupOf(preset)) : Color.Style.Action.Restart;

		if (!UiWidgets.IconButton(gui, rect, selected ? UiIcon.Check : UiIcon.Sliders, preset.DisplayName, accent))
		{
			return false;
		}

		registry.Pick(preset);

		return true;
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

	/// <summary>Step 1: a hunt of your own, or the Community Medal Hunt. Multiplayer opens its own rules under it.</summary>
	private void DrawPlayers(ImGui gui, RunSettings setup)
	{
		Step(gui, 1, "PLAYERS");
		setup.Multiplayer = UiFields.Choice(gui, "Players", setup.Multiplayer, _players,
			multiplayer => multiplayer ? "Multiplayer" : "Singleplayer");
		DrawCommunityStop(gui);

		if (!setup.Multiplayer)
		{
			Note(gui, "A hunt of your own, in a private lobby.");
			return;
		}

		Note(gui, "It runs in the lobby you host, or opens one of its own. Only you need the mod: everyone else "
		          + "follows it on the server message, the leaderboard and the chat.");
		gui.BeginIndent();
		setup.Mode = UiFields.Choice(gui, "Mode", setup.Mode, _multiplayerModes, ModeName);
		Note(gui, ModeNote(setup.Mode));
		DrawPointTable(gui, setup);
		setup.Lobby = UiFields.Choice(gui, "Lobby", setup.Lobby, _lobbyKinds, kind => kind.ToString());
		Note(gui, LobbyNote(setup.Lobby));
		UiFields.Text(gui, "Lobby Name", Plugin.Instance.MyConfig.LobbyName);
		Note(gui, "Only for a lobby the hunt opens. A lobby you already host keeps its name.");
		DrawAdvances(gui, setup);
		DrawAdvanceValue(gui, setup);
		gui.EndIndent();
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
			DrawOrder(gui, setup);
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

	/// <summary>Cards in rows of <paramref name="columns" />, each drawn by <paramref name="card" />.</summary>
	/// <returns>True when any card returned true.</returns>
	private static bool DrawGrid<T>(ImGui gui, IReadOnlyList<T> items, float height, int columns,
		Func<ImRect, T, bool> card)
	{
		bool any = false;

		for (int first = 0; first < items.Count; first += columns)
		{
			ImRect row = UiMetrics.CardRow(gui, height);

			any = DrawGridRow(gui, row, items.Skip(first).Take(columns).ToList(), columns, card) || any;
		}

		return any;
	}

	private static bool DrawGridRow<T>(ImGui gui, ImRect row, List<T> items, int columns, Func<ImRect, T, bool> card)
	{
		bool any = false;

		for (int column = 0; column < items.Count; column++)
		{
			any = card(UiWidgets.CardColumn(gui, row, column, columns), items[column]) || any;
		}

		return any;
	}

	private void DrawSetupPlaylist(ImGui gui, RunSettings setup)
	{
		ApplyPlaylist(setup);
		DrawPlaylistButton(gui, _appliedPlaylist);
	}

	/// <summary>The playlist in its own order, or shuffled anew for every run.</summary>
	private static void DrawOrder(ImGui gui, RunSettings setup)
	{
		setup.ShufflePlaylist = UiFields.Choice(gui, "Order", setup.ShufflePlaylist, _yesNo,
			shuffled => shuffled ? "Random" : "Playlist order");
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
