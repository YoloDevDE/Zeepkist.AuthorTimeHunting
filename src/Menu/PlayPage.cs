using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Share;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Master.States;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The Play page both ATH menus share: a run left behind to resume or stop, the gamemodes in columns beside the
///     card that describes them, the setup the player makes their own, the playlist picker, and the button that starts the hunt.
/// </summary>
public class PlayPage
{
	public const string FreeSkipsNote = "The skips the hunt starts with that cost no time.";

	public const string ConsolationNote = "The medal under the target that lets you skip for free, as a consolation.";

	public const string TimeLimitNote = "How long the hunt runs until the clock hits zero.";

	public const string OvertimeNote =
		"Enabled: when the clock hits zero mid-attempt, finish under the target to still take it. " +
		"Disabled: the hunt is over the moment the clock hits zero.";

	public const string PenaltyNote = "What a skip costs off the clock.";

	/// <summary>How tall a row of the category and mode columns is, in rows.</summary>
	private const float _menuRowRows = 1.6f;

	/// <summary>
	///     How much of the page's width the kinds take, the categories beside them and the modes beside those. The card
	///     has the rest.
	/// </summary>
	private const float _kindShare = 0.19f;

	private const float _categoryShare = 0.21f;

	private const float _modeShare = 0.23f;

	/// <summary>The least room for the rules and for the trophies under a gamemode's card, in rows.</summary>
	private const float _rulesRows = 8f;

	private const float _trophyRows = 7f;

	/// <summary>How tall the code over the rules is, in rows, and how big its text is.</summary>
	private const float _codeRows = 1.1f;

	private const float _codeSize = 1.15f;

	/// <summary>The least rows a gamemode's card gets.</summary>
	private const float _cardRows = 10f;

	/// <summary>How much of the height beside the columns the rules and the trophies take. The card has the rest.</summary>
	private const float _rulesShare = 0.31f;

	private const float _trophyShare = 0.26f;

	/// <summary>How many eligible trophies stand side by side under Start Hunt.</summary>
	private const int _setupTrophyColumns = 3;

	/// <summary>How much of the row over the tabs Show Disabled Settings takes; Undo and Redo have the rest.</summary>
	private const float _toolsShare = 0.6f;

	/// <summary>The line between Create Gamemode and the saved ones, with its room, in rows.</summary>
	private const float _ruleRows = 0.4f;

	private const string _singleplayerDescription =
		"A hunt of your own, in a private lobby: the Author Time Hunt, the other medals, special pools of levels and " +
		"your playlists.";

	private const string _multiplayerDescription =
		"Hunt with the whole lobby, as one team or every player for themselves, in the lobby you host or one the hunt " +
		"opens.\n-# Only you need the mod";

	private const string _customDescription =
		"The gamemodes you made yourself, ready to start, and Create Gamemode to build another, rule by rule.";

	private const string _createKey = "create";

	private const string _createLabel = "Create Gamemode";

	private const string _savedKey = "saved";

	private const string _createDescription =
		"Set every rule yourself: players, levels, medals, the clock and when the hunt ends. Then save it, or share it " +
		"as a code.";

	/// <summary>How tall Start Hunt is, in button heights. Tall enough for its word and why it is gray.</summary>
	private const float _startRows = 2.4f;

	/// <summary>How big a headline in a tab is, as a multiple of the theme's text.</summary>
	private const float _headlineSize = 1.4f;

	/// <summary>How tall a line of the changes on Save &amp; Play is, in rows, and how much of it the rule's name takes.</summary>
	private const float _changeRows = 1.1f;

	private const float _changeLabelShare = 0.26f;

	/// <summary>How wide the bar at a changed rule is, and how big the preset's value is written under it.</summary>
	private const float _markWidth = 4f;

	private const float _standardSize = 0.78f;

	private const int _clockStartMs = 3600000;

	private const int _clockPenaltyMs = 300000;

	/// <summary>The medals or levels a hunt ends after, once they are switched on.</summary>
	private const int _endCountStart = 10;

	/// <summary>How often Paste Code reads the clipboard again to see whether it holds a rule code.</summary>
	private const float _clipboardCheckSeconds = 0.5f;

	/// <summary>The longest clipboard that is read as a code at all. A code of seven words is far shorter.</summary>
	private const int _longestCode = 200;

	private const string _endDescription =
		"Check as many as you like: the first one reached ends the hunt. Time reached: the clock runs out. X Medals: " +
		"enough medals are taken. X Levels: enough levels are played.";

	private const string _endlessDescription =
		"Turns the other three off: the hunt runs until you end it, or its playlist is through.";

	private const string _endHint = "Pick one or more. The first one reached ends the hunt.";

	/// <summary>The level pools step 4 offers, in the order of their cards.</summary>
	private static readonly LevelPool[] _pools = [LevelPool.Any, LevelPool.NoRecords, LevelPool.Unbeaten, LevelPool.Beaten];

	/// <summary>The fewest and the most records a random level can be asked for, 0 for any number.</summary>
	private static readonly int[] _leastRecords = [0, 5, 10, 20, 50, 100, 200];

	private static readonly int[] _mostRecords = [0, 5, 10, 20, 50];

	/// <summary>The minutes a level can give in singleplayer, and the lives a hunt can have, 0 for no limit.</summary>
	private static readonly int[] _levelLimits = [0, 1, 2, 3, 5, 10, 15];

	private static readonly int[] _lives = [0, 1, 2, 3, 5, 10];

	/// <summary>What a playlist does once it is through, in the order of their cards.</summary>
	private static readonly PlaylistEnd[] _playlistEnds =
	[
		PlaylistEnd.EndHunt, PlaylistEnd.StartOver, PlaylistEnd.Missed, PlaylistEnd.RandomLevels, PlaylistEnd.AdventureLevels,
	];

	private static readonly FinishPause[] _finishPauses = [FinishPause.FinishLine, FinishPause.AllCheckpoints, FinishPause.Never];

	/// <summary>The two answers of a yes or no row, yes first.</summary>
	private static readonly bool[] _yesNo = [true, false];

	/// <summary>Whether the hunt is for the whole lobby: Singleplayer first, then Multiplayer.</summary>
	private static readonly bool[] _players = [false, true];

	private static readonly HostSkip[] _hostSkips = [HostSkip.OutsideSnipe, HostSkip.Always, HostSkip.ByVote];

	private static readonly LobbyKind[] _lobbyKinds = [LobbyKind.Public, LobbyKind.Private];

	/// <summary>How many teams a multiplayer hunt can have. 0 is as many as the players fill.</summary>
	private static readonly int[] _teamCounts = [1, 2, 3, 4, 5, 6, 8, 0];

	/// <summary>How many players a team takes. 0 is any number, which only a set number of teams can have.</summary>
	private static readonly int[] _teamSizes = [0, 1, 2, 3, 4, 5, 6, 8];

	private static readonly PointTable[] _pointTables = [PointTable.Fixed, PointTable.ByCount];

	/// <summary>The modes whose card shows the mod's official picture: the hunt as the picture shows it.</summary>
	private static readonly string[] _officialPictureModes = ["normal", "classic"];

	/// <summary>What can end a hunt, together or alone. Without any of them it has no limit.</summary>
	private static readonly HuntEnd[] _huntEnds = [HuntEnd.Time, HuntEnd.Medals, HuntEnd.Levels];

	private static readonly PenaltyExtra[] _penaltyExtras =
	[
		PenaltyExtra.None, PenaltyExtra.MedalTime, PenaltyExtra.TimeLeft, PenaltyExtra.TimePassed,
	];

	/// <summary>The shares of the clock a skip can cost, in percent.</summary>
	private static readonly int[] _penaltyPercents = [1, 5, 10, 15, 20, 25, 30, 40, 50, 75];

	private static readonly SetupTab[] _setupTabs =
	[
		SetupTab.Presets, SetupTab.Lobby, SetupTab.Levels, SetupTab.Target, SetupTab.Clock, SetupTab.Skips, SetupTab.Save,
	];

	private static readonly PlayKind[] _kinds = [PlayKind.Singleplayer, PlayKind.Multiplayer, PlayKind.Custom];

	private static readonly LevelAdvance[] _advances =
	[
		LevelAdvance.SnipeWindow, LevelAdvance.SnipeOrQuota, LevelAdvance.Quota, LevelAdvance.FixedTimer, LevelAdvance.Manual,
	];

	/// <summary>The fewest players a quota by share needs. 0 is no minimum.</summary>
	private static readonly int[] _quotaLeast = [0, 2, 3, 4, 5, 6, 8, 10];

	/// <summary>How many minutes a level runs before the lobby can vote it away. 0 is at once.</summary>
	private static readonly int[] _voteMinutes = [0, 1, 2, 3, 5, 10, 15];

	/// <summary>The counts that can end a hunt, without the 0 that means it is switched off.</summary>
	private static readonly int[] _endCounts = RuleCode.EndCounts.Where(count => count > 0).ToArray();

	/// <summary>The cards side by side across the whole page.</summary>
	private readonly int _modeColumns;

	private readonly PlaylistPicker _playlists = new();

	/// <summary>The rules of every gamemode looked at since the page opened, as they were changed under its card.</summary>
	private readonly Dictionary<string, RunSettings> _quickRules = new();

	private readonly SavePrompt _savePrompt = new();

	/// <summary>The setup on the left, what the pointed row does on the right.</summary>
	private readonly UiDescribedPage _setupPage = new();

	private readonly UiTabs _setupTabBar = new();

	private readonly SetupSummary _summary = new();

	/// <summary>The picked levels last put into the setup, so they are copied in once, not every frame.</summary>
	private PlaylistSaveJSON _appliedPlaylist;

	/// <summary>The category whose modes the third column lists, by its group's id. Null until drawn.</summary>
	private string _category;

	/// <summary>Where the category column sat last frame, so B knows the focus was on a category.</summary>
	private ImRect _categoryColumn;

	/// <summary>When the clipboard was last read for <see cref="_clipboardCode" />.</summary>
	private float _clipboardCheckedAt = float.MinValue;

	/// <summary>The rule code on the clipboard when it was last read, or null when it held none.</summary>
	private string _clipboardCode;

	/// <summary>Why the code typed last was not used, or null.</summary>
	private string _codeError;

	/// <summary>Right was pressed on a gamemode: the next frame puts the focus on its Play.</summary>
	private bool _focusPlay;

	/// <summary>What the player changed in the setup since it opened, null before that.</summary>
	private SetupHistory _history;

	/// <summary>The kind whose categories the second column lists. Null until drawn.</summary>
	private PlayKind? _kind;

	/// <summary>Where the mode column sat last frame, so B knows the focus was on a mode.</summary>
	private ImRect _modeColumn;

	/// <summary>The gamemode whose card the page opens on, or null for the card of its category.</summary>
	private Gamemode _opensOn;

	/// <summary>A click picked the shown gamemode, so pointing at another one does not change the card.</summary>
	private bool _pinned;

	/// <summary>Where the quick edit sat last frame, so B knows the focus was in it.</summary>
	private ImRect _quickArea;

	/// <summary>B left the modes, or A pressed a kind: the next frame puts the focus on the selected category.</summary>
	private bool _refocusCategory;

	/// <summary>B left the categories: the next frame puts the focus back on the selected kind.</summary>
	private bool _refocusKind;

	/// <summary>A on a category: the next frame puts the focus on its first mode.</summary>
	private bool _refocusMode;

	/// <summary>B left the buttons on the card: the next frame puts the focus back on the mode it describes.</summary>
	private bool _refocusShown;

	/// <summary>The name the setup is saved under: what the player typed, or the saved setup loaded last.</summary>
	private string _saveName = "";

	/// <summary>The tab of the setup that is open.</summary>
	private SetupTab _setupTab = SetupTab.Presets;

	/// <summary>The gamemode the detail card describes: the one under the pointer or the focus last.</summary>
	private ModeDetail _shown;

	/// <summary>The setup's code the field was last filled with, so a changed setup fills it again.</summary>
	private string _shownCode;

	/// <summary>A playlist mode was pressed, so the playlist picked next starts it.</summary>
	private bool _startAfterPick;

	/// <summary>What the code field holds: the setup's code, or what the player typed over it.</summary>
	private string _typedCode = "";

	/// <summary>The code of the setup the player last left without saving, so ATH does not ask about it again.</summary>
	private string _unsavedCode;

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

	/// <summary>How many steps back stay on this page: the playlists can lie over the setup.</summary>
	public int Depth => (PickingPlaylist ? 1 : 0) + (Customizing ? 1 : 0);

	/// <summary>The rules every reset button of the setup goes back to: those of the preset it starts from.</summary>
	private static RunSettings Preset => Plugin.Instance.Services.Gamemodes.PresetRules;

	/// <summary>The same with a clock, for the rows that need one: the hour's, when the preset has none.</summary>
	private static RunSettings TimedPreset => Preset.Timed ? Preset : ClockPreview(Preset);

	public static string AccessNote(LobbyKind kind)
	{
		return kind switch
		{
			LobbyKind.Private => "Private: a lobby the hunt opens stays off the room list, players join by its room ID. " +
			                     "Once the hunt starts, the teams are fixed: whoever comes later can drive along, but " +
			                     "their times do not count.",
			_ => "Public: a lobby the hunt opens shows on the room list. Players come and go as they like, and who joins " +
			     "later gets a team too.",
		};
	}

	public static string AdvanceName(LevelAdvance advance)
	{
		return advance switch
		{
			LevelAdvance.SnipeWindow => "Snipe",
			LevelAdvance.FixedTimer => "Timer",
			LevelAdvance.Quota => "Quota",
			LevelAdvance.SnipeOrQuota => "Snipe or Quota",
			_ => "Manual",
		};
	}

	public static string FinishPauseName(FinishPause pause)
	{
		return pause switch
		{
			FinishPause.AllCheckpoints => "Finish + All CPs",
			FinishPause.Never => "Never",
			_ => "Finish (Any%)",
		};
	}

	/// <summary>"Not in a Snipe", or "Always" where there is no snipe to wait for.</summary>
	public static string HostSkipName(RunSettings settings, HostSkip skip)
	{
		return skip switch
		{
			HostSkip.ByVote => "Never",
			HostSkip.OutsideSnipe when settings.HasSnipe => "Not in a Snipe",
			_ => "Always",
		};
	}

	public static string MedalChoiceName(HuntMedal medal)
	{
		return medal switch
		{
			HuntMedal.WorldRecord => "WR",
			HuntMedal.Author => "AT",
			HuntMedal.AnyTime => "Any",
			_ => RunSettings.NameOf(medal),
		};
	}

	public static Texture2D MedalPicture(HuntMedal medal)
	{
		return Plugin.Instance.Services.Medals.Of(medal);
	}

	/// <summary>"45 min", "1 h 30 min", "24 h".</summary>
	public static string MinutesName(int minutes)
	{
		if (minutes < 60)
		{
			return $"{minutes} min";
		}

		return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
	}

	public static string PointTableName(PointTable table)
	{
		return table switch
		{
			PointTable.ByCount => "By Count",
			_ => "Fixed",
		};
	}

	public static string PoolName(LevelPool pool)
	{
		return pool switch
		{
			LevelPool.NoRecords => "No records",
			LevelPool.Unbeaten => "Unbeaten Medal",
			LevelPool.Beaten => "Beaten Medal",
			_ => "Any",
		};
	}

	/// <summary>Whole minutes as minutes, anything else as seconds: "5 min", "90 s".</summary>
	public static string SecondsName(int seconds)
	{
		if (seconds < 60 || seconds % 60 != 0)
		{
			return $"{seconds} s";
		}

		return MinutesName(seconds / 60);
	}

	/// <summary>Starts the setup: as a Community Medal Hunt, as a duel once an opponent is picked, or as a singleplayer hunt.</summary>
	public static void Start()
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;

		if (registry.Setup.Multiplayer)
		{
			AthRequests.StartCommunity();
			return;
		}

		if (registry.Setup.Duel)
		{
			Plugin.Instance.Services.Duel.Choose();
			return;
		}

		AthRequests.Start();
	}

	/// <summary>
	///     Holds <paramref name="leave" /> back and asks whether to save, when the setup is open with rules of the
	///     player's own that are not saved. False when there is nothing to ask.
	/// </summary>
	public bool AsksToSave(Action leave)
	{
		if (!Customizing || !Unsaved(Plugin.Instance.Services.Gamemodes))
		{
			return false;
		}

		_savePrompt.Open(leave, _saveName);

		return true;
	}

	/// <summary>Closes the question whether to save. False when it is not asked.</summary>
	public bool Dismiss()
	{
		if (!_savePrompt.Visible)
		{
			return false;
		}

		_savePrompt.Close();

		return true;
	}

	/// <returns>True when a gamemode or Start Hunt was held and the hunt can start.</returns>
	public bool Draw(ImGui gui)
	{
		GamemodeRegistry registry = Plugin.Instance.Services.Gamemodes;

		if (_savePrompt.Visible)
		{
			DrawSavePrompt(gui, registry);

			return false;
		}

		if (PickingPlaylist)
		{
			return DrawPlaylists(gui, registry.Setup);
		}

		if (!Customizing)
		{
			DrawUnfinishedRun(gui);

			return DrawPresets(gui, registry);
		}

		Gamemode mode = registry.Current();

		_setupPage.About = (TabName(_setupTab), TabNote(_setupTab));

		bool start = _setupPage.Draw(
			gui,
			() => DrawSetupHeader(gui),
			() => DrawSetup(gui, registry),
			mode.DisplayName,
			mode.Description
		);

		return DrawAside(gui, registry, mode) || start;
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

		LeaveSetup();
	}

	/// <summary>The gamemodes with this one picked.</summary>
	public void OpenGamemode(Gamemode preset)
	{
		GamemodeGroup group = Plugin.Instance.Services.Gamemodes.GroupOf(preset);

		OpenKind(group.Multiplayer ? PlayKind.Multiplayer : PlayKind.Singleplayer);
		_category = group.Id;
		_opensOn = preset;
	}

	public void OpenKind(PlayKind kind)
	{
		Reset();
		_kind = kind;
	}

	/// <summary>The question whether to save, with nothing waiting for the answer.</summary>
	public void OpenSavePrompt()
	{
		_savePrompt.Open(
			() =>
			{
			},
			_saveName
		);
	}

	/// <summary>Create Gamemode on this tab, with the rules in use.</summary>
	public void OpenTab(SetupTab tab)
	{
		Reset();
		_setupTab = tab;
		_setupPage.Forget();
		OpenSetup(Plugin.Instance.Services.Gamemodes);
	}

	/// <summary>The gamemodes, as a freshly opened page shows them.</summary>
	public void Reset()
	{
		_savePrompt.Close();
		PickingPlaylist = false;
		Customizing = false;
		_setupTab = SetupTab.Presets;
		_startAfterPick = false;
		_shown = null;
		_pinned = false;
		_quickRules.Clear();
		_category = null;
		_kind = null;
		_opensOn = null;
		_refocusCategory = false;
		_refocusKind = false;
		_refocusMode = false;
		_refocusShown = false;
	}

	/// <summary>
	///     B with the focus on a mode or a category: the focus goes back one column. It also closes the question
	///     whether to save. False when there was nothing to step back from.
	/// </summary>
	public bool StepBack()
	{
		if (Dismiss())
		{
			return true;
		}

		if (CanGoBack)
		{
			return false;
		}

		if (UiFocus.FocusedIn(_quickArea))
		{
			_refocusShown = true;
			return true;
		}

		if (UiFocus.FocusedIn(_modeColumn))
		{
			_refocusCategory = true;
			return true;
		}

		if (!UiFocus.FocusedIn(_categoryColumn))
		{
			return false;
		}

		_refocusKind = true;

		return true;
	}

	/// <summary>When the lobby moves on to the next level. Manual leaves it to the skips.</summary>
	private static string AdvanceNote(LevelAdvance advance)
	{
		return advance switch
		{
			LevelAdvance.SnipeWindow => "Snipe: the first medal on a level starts a countdown. When it runs out, the " +
			                            "lobby moves on.",
			LevelAdvance.FixedTimer =>
				"Timer: every level runs as long, medal or not. Then the lobby moves on. Leaving a level " +
				"nobody took costs what a skip costs.",
			LevelAdvance.Quota => "Quota: the lobby moves on once enough of it has the medal.",
			LevelAdvance.SnipeOrQuota =>
				"Snipe or Quota: the first medal on a level starts a countdown. The lobby moves on when " +
				"it runs out, or sooner once enough of the lobby has the medal.",
			_ => "Manual: the lobby only moves on by a skip - the host's, or a vote.",
		};
	}

	/// <summary>Whether Y or a right click asks to edit the gamemode of the row under the focus or the pointer.</summary>
	private static bool AsksToEdit(ImGui gui, ImRect row)
	{
		UiFocus.Listen(UiHotkey.Edit, "Edit");

		return UiFocus.PressedY(row) || (Input.GetMouseButtonDown(1) && row.Contains(gui.Input.MousePosition));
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
			return "Pick a playlist or a level first.";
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

	/// <summary>No cap, then every clock step from the start up.</summary>
	private static List<int> CapSteps(int start)
	{
		return [0, .. RuleCode.ClockMinutes.Where(minutes => minutes >= start)];
	}

	/// <summary>What the categories' card says: what the group's presets have in common, with its first one's symbol.</summary>
	private static ModeDetail CategoryDetail(ImGui gui, GamemodeRegistry registry, string key)
	{
		GamemodeGroup group = registry.Groups.First(candidate => candidate.Id == key);
		ModeDetail detail = new(
			CategoryKey(key),
			group.Name,
			group.Description,
			null,
			GroupAccent(registry, group),
			(square, colour) => DrawGroupSymbol(gui, square, colour, group)
		);

		detail.Picture = ReferenceEquals(group, registry.Groups[0]) ? Plugin.Instance.Services.Thumbnail.Texture : null;

		return detail;
	}

	private static string CategoryKey(string key)
	{
		return $"category:{key}";
	}

	/// <summary>
	///     A row that says what the preset has once it is <paramref name="changed" />: a bar at its left, the
	///     <paramref name="standard" /> small in the room under it, so no row moves, and a reset button.
	/// </summary>
	/// <returns>Whether the reset button was pressed.</returns>
	private static bool ChangeableRow(ImGui gui, bool changed, string standard, Action draw)
	{
		float gap = UiMetrics.Gap(gui);
		float top = gui.AddLayoutRect(gui.GetLayoutWidth(), 0f).Top - gap;
		bool reset = RoomyRow(gui, changed, draw);

		if (!changed || UiFields.Disabled)
		{
			return reset;
		}

		ImRect end = gui.AddLayoutRect(gui.GetLayoutWidth(), 0f);
		float bottom = end.Top + gui.Style.Layout.Spacing;
		float label = UiMetrics.LabelWidth(end.W);
		ImRect note = new(end.X + label, end.Top - gap, end.W - label, bottom - end.Top + gap);

		gui.Canvas.Rect(new ImRect(end.X - gap * 0.6f, bottom, _markWidth, top - bottom), SetupChanges.Accent);
		UiText.Draw(gui, $"Default: {standard}", SetupChanges.Accent, note, gui.Style.Layout.TextSize * _standardSize, 0f);

		return reset;
	}

	/// <summary>Two options side by side or more as a dropdown, with a reset button.</summary>
	private static T Choice<T>(
		ImGui gui,
		string label,
		T value,
		T preset,
		IReadOnlyList<T> options,
		Func<T, string> name,
		string description
	)
	{
		return Choice(gui, label, value, preset, options, name, null, description);
	}

	/// <summary>The same, each option with a picture before its name.</summary>
	private static T Choice<T>(
		ImGui gui,
		string label,
		T value,
		T preset,
		IReadOnlyList<T> options,
		Func<T, string> name,
		Func<T, Texture2D> picture,
		string description
	)
	{
		return Resettable(
			gui,
			value,
			preset,
			name(preset),
			() => UiFields.Choice(gui, label, value, options, name, picture, description)
		);
	}

	/// <summary>The setup with the hour's clock a switched-on time limit starts with.</summary>
	private static RunSettings ClockPreview(RunSettings settings)
	{
		RunSettings preview = settings.Copy();

		SetClock(preview, true);

		return preview;
	}

	private static ModeDetail CreateDetail(ImGui gui)
	{
		return new ModeDetail(_createKey, _createLabel, _createDescription, null, Color.Style.Action.Resume, SlidersSymbol(gui));
	}

	/// <summary>Asked and found down. Not asked yet does not hold a hunt back.</summary>
	private static bool Down(HealthStatus status)
	{
		return status.Checked && !status.IsUp;
	}

	/// <summary>
	///     What the shown gamemode is about: its card, under it its rules with their code, or what the quick edit's row under
	///     the pointer does, as in Create Gamemode, and at the bottom what it can earn.
	/// </summary>
	private static void DrawAbout(ImGui gui, ImRect island, ModeDetail shown, float gap)
	{
		if (shown.Settings == null)
		{
			ModeDetailCard.Draw(gui, island, shown, [], null);
			return;
		}

		float trophies = island.H * _trophyShare;
		float rules = island.H * _rulesShare;
		float card = island.H - trophies - rules - gap * 2f;
		ImRect middle = new(island.X, island.Y + trophies + gap, island.W, rules);

		ModeDetailCard.Draw(gui, new ImRect(island.X, island.Top - card, island.W, card), shown, [], RunBlocker(shown.Settings));
		DrawTrophies(gui, new ImRect(island.X, island.Y, island.W, trophies), shown);

		if (UiFields.Pointed == null)
		{
			DrawRules(gui, middle, shown);
			return;
		}

		DrawPointed(gui, middle, UiFields.Pointed.Value.Label, UiFields.Pointed.Value.Description);
	}

	/// <summary>What the chosen way of moving on needs. Manual needs nothing.</summary>
	private static void DrawAdvance(ImGui gui, RunSettings settings)
	{
		LevelAdvance advance = settings.Advance;

		DrawRows(gui, settings, settings.HasSnipe, rules => DrawSnipe(gui, rules));
		DrawRows(gui, settings, advance == LevelAdvance.FixedTimer, rules => DrawLevelTime(gui, rules));
		DrawRows(gui, settings, settings.HasQuota, rules => DrawQuota(gui, rules));
		DrawRows(gui, settings, advance == LevelAdvance.Quota, rules => DrawLevelCap(gui, rules));
	}

	/// <summary>How many attempts a level gives before it is lost.</summary>
	private static void DrawAttempts(ImGui gui, RunSettings settings)
	{
		settings.AttemptsPerLevel = Number(
			gui,
			"Attempts per Level",
			RuleNumbers.Attempts,
			settings.AttemptsPerLevel,
			Preset.AttemptsPerLevel,
			RuleCode.AttemptCounts,
			count => count == 0 ? "Unlimited" : count.ToString(),
			"Unlimited: drive a level until you take its medal or skip it. With a limit, the respawn after " +
			"the last attempt loses the level: ATH skips it, at the price any skip has. The last attempt cannot be paused."
		);
	}

	/// <summary>The medal that earns the time gain, and how full the clock may get.</summary>
	private static void DrawBonus(ImGui gui, RunSettings settings)
	{
		settings.BonusMedal = Choice(
			gui,
			"Time Gain Medal",
			settings.BonusMedal,
			Preset.BonusMedal,
			RunSettings.Ladder,
			MedalChoiceName,
			MedalPicture,
			UiCardText.Plain($"The medal that puts the time back. {GamemodeRules.Bonus(settings)}")
		);

		int start = settings.DurationMs / 60000;
		int cap = Number(
			gui,
			"Max Time on Clock",
			RuleNumbers.TimeCap,
			settings.ClockCapMs / 60000,
			Preset.ClockCapMs / 60000,
			CapSteps(start),
			minutes => minutes == 0 ? "No cap" : MinutesName(minutes),
			"The most the clock can hold. No cap lets it grow without a limit."
		);

		settings.ClockCapMs = cap <= 0 ? 0 : Math.Max(cap, start) * 60000;
	}

	/// <summary>
	///     The Broken symbol in red at the right of a saved setup whose code this version no longer reads, so it shows
	///     before it is pressed.
	/// </summary>
	private static void DrawBrokenMark(ImGui gui, ImRect rect, GamemodeRegistry registry, SavedGamemode gamemode)
	{
		if (registry.ParseCode(gamemode.Code) != null)
		{
			return;
		}

		float size = rect.H * 0.6f;

		UiIcons.Draw(
			gui,
			new ImRect(rect.Right - size * 1.4f, rect.Center.y - size * 0.5f, size, size),
			UiIcon.Warning,
			Color.Style.Status.Bad
		);
	}

	private static void DrawChange(ImGui gui, SetupChange change)
	{
		ImRect row = UiMetrics.Row(gui, _changeRows);
		float pad = UiMetrics.Gap(gui);
		ImRect inner = new(row.X + pad, row.Y, row.W - pad * 2f, row.H);
		ImRect label = inner.TakeLeft(inner.W * _changeLabelShare, pad, out ImRect values);

		gui.Canvas.Rect(row, Color.Style.Surface.Tile, row.H * 0.2f);
		gui.Canvas.Rect(new ImRect(row.X, row.Y, _markWidth, row.H), SetupChanges.Accent);
		UiText.Left(gui, change.Label, Color.Style.Text.Muted, label);
		UiText.Left(gui, change.Now, Color.Style.Text.Strong, UiWidgets.Column(gui, values, 0, 2));
		UiText.Left(gui, $"was {change.Before}", SetupChanges.Accent, UiWidgets.Column(gui, values, 1, 2));
	}

	/// <summary>Every rule that is no longer the preset's: what it is now, and what the preset has.</summary>
	private static void DrawChanges(ImGui gui, GamemodeRegistry registry)
	{
		List<SetupChange> changes = SetupChanges.Of(registry.Setup, Preset);
		string preset = registry.Selected.DisplayName;

		if (changes.Count == 0)
		{
			Headline(gui, "What You Changed", $"Nothing yet: it plays exactly like {preset}.");
			return;
		}

		Headline(gui, "What You Changed", $"You started from {preset}. This is different now:");

		foreach (SetupChange change in changes)
		{
			DrawChange(gui, change);
		}
	}

	/// <summary>What ends the hunt, its clock if it has one, and what stops that clock.</summary>
	private static void DrawClock(ImGui gui, RunSettings setup)
	{
		DrawEnd(gui, setup);
		DrawRows(
			gui,
			setup,
			setup.Timed,
			rules =>
			{
				Section(gui, "CLOCK");
				DrawTimeLimit(gui, rules.Timed ? rules : ClockPreview(rules));
			}
		);

		Section(gui, "PAUSES");
		DrawClockStops(gui, setup);
	}

	/// <summary>
	///     Which finish stops the clock until the next attempt - in Singleplayer, with others it never stops for one
	///     player - and whether ATH Pause may stop it.
	/// </summary>
	private static void DrawClockStops(ImGui gui, RunSettings setup)
	{
		DrawRows(
			gui,
			setup,
			!setup.HasOthers,
			rules => rules.FinishPause = Choice(
				gui,
				"Pause at Finish",
				rules.FinishPause,
				Preset.FinishPause,
				_finishPauses,
				FinishPauseName,
				"Finish (Any%): crossing the finish stops the clock until you respawn, even with a " +
				"checkpoint missed. Finish + All CPs: only a finish with every checkpoint does. Never: the clock runs " +
				"on until ATH Pause."
			)
		);
		setup.PauseAllowed = Choice(
			gui,
			"ATH Pause",
			setup.PauseAllowed,
			Preset.PauseAllowed,
			_yesNo,
			allowed => allowed ? "Allowed" : "Never",
			"Allowed: ATH Pause in the pause menu stops the clock for a break. Never: no break, the clock always runs."
		);
	}

	/// <summary>A mode still to come: grayed out, and a press does nothing.</summary>
	private static void DrawComingSoonRow(ImGui gui, ImRect rect, string label)
	{
		UiFields.BeginDisabled(gui, true);
		UiWidgets.MenuRow(gui, rect, label, Color.Style.Action.Restart, false, false);
		UiFields.EndDisabled(gui);
	}

	private static void DrawCommunityStop(ImGui gui)
	{
		if (!StateMasterCommunityHunt.IsActive)
		{
			return;
		}

		ImRect stop = UiMetrics.ButtonRow(gui);

		if (!UiHold.Button(
			    gui,
			    stop,
			    "Hold Stop Community Hunt to end it for the whole lobby",
			    () => UiWidgets.IconButton(gui, stop, UiIcon.Stop, "Stop Community Hunt", Color.Style.Action.Stop)
		    ))
		{
			return;
		}

		AthRequests.Stop();
	}

	/// <summary>The medal under the target that skips for free. A step past the last medal stays set, for a faster target.</summary>
	private static void DrawConsolation(ImGui gui, RunSettings settings, List<int> steps, string skips)
	{
		int goal = RunSettings.LadderIndex(settings.Goal);
		int shown = RunSettings.LadderIndex(settings.SkipMedal) - goal;
		int picked = Choice(
			gui,
			"Consolation Skip",
			shown,
			Math.Min(Preset.SkipStep, steps.Count - 1),
			steps,
			step => step == 0 ? "None" : MedalChoiceName(RunSettings.Ladder[goal + step]),
			step => step == 0 ? null : MedalPicture(RunSettings.Ladder[goal + step]),
			$"{ConsolationNote} {skips}"
		);

		if (picked == shown)
		{
			return;
		}

		settings.SkipStep = picked;
	}

	/// <summary>The setup's code and a button that copies it.</summary>
	private static void DrawCopyCode(ImGui gui, string code)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect label = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect value);
		ImRect words = UiWidgets.Column(gui, value, 0, 2);
		ImRect button = UiWidgets.Column(gui, value, 1, 2);

		UiFields.Describe(
			gui,
			row,
			"Rule Code",
			"Every setup has a code of five words, a multiplayer hunt one or two more, " +
			"and numbers you typed follow at the end, like -T47. Copy it to share your " +
			"rules. Others paste it on their Presets tab."
		);
		UiText.Left(gui, "Rule Code", Color.Style.Text.Muted, label);
		UiText.Draw(gui, code, Color.Style.Text.Strong, words, UiText.Fit(gui, code, gui.Style.Layout.TextSize, words.W), 0f);

		if (UiWidgets.IconButton(gui, button, UiIcon.Copy, "Copy Code", Color.Style.Action.Skip))
		{
			RuleCodeClipboard.Copy(code);
		}
	}

	/// <summary>
	///     What ends the hunt: the time limit, a count of medals, a count of levels, the first one reached, or no limit
	///     at all. The counts that are on stand under it, the time limit under Clock.
	/// </summary>
	private static void DrawEnd(ImGui gui, RunSettings setup)
	{
		bool changed = _huntEnds.Any(end => Ends(setup, end) != Ends(Preset, end));

		if (ChangeableRow(gui, changed, EndNames(Preset), () => DrawEnds(gui, setup)))
		{
			ResetEnds(setup);
		}

		gui.BeginIndent();
		DrawRows(
			gui,
			setup,
			setup.EndTargets > 0,
			rules => rules.EndTargets = Number(
				gui,
				"Medals",
				RuleNumbers.EndTargets,
				EndCount(rules.EndTargets),
				EndCount(Preset.EndTargets),
				_endCounts,
				count => count.ToString(),
				"The hunt ends once this many medals are taken. In multiplayer a level counts once, however many players take it."
			)
		);
		DrawRows(gui, setup, setup.EndLevels > 0, rules => DrawEndLevels(gui, rules));
		gui.EndIndent();
		DrawRows(
			gui,
			setup,
			!setup.Multiplayer,
			rules => rules.Lives = Number(
				gui,
				"Lives",
				RuleNumbers.Lives,
				rules.Lives,
				Preset.Lives,
				_lives,
				count => count == 0 ? "Unlimited" : count.ToString(),
				"Every level you leave without its target costs a life, and without lives the hunt is over. A free skip or a broken " +
				"level costs none."
			)
		);
		DrawRows(
			gui,
			setup,
			!setup.Multiplayer,
			rules => rules.Cards = Switch(
				gui,
				"Cards",
				rules.Cards,
				Preset.Cards,
				"After every 3 levels you pick 1 of 3 cards: good ones when you took most of them, else bad ones. In a duel after " +
				"every level. They change the next levels."
			)
		);
	}

	private static void DrawEndBox(ImGui gui, ImRect rect, RunSettings setup, HuntEnd end, string description)
	{
		bool on = Ends(setup, end);

		if (UiFields.Toggle(gui, rect, EndName(end), on, description) == on)
		{
			return;
		}

		PressEnd(setup, end);
	}

	/// <summary>How many levels end the hunt, and whether the broken ones are among them.</summary>
	private static void DrawEndLevels(ImGui gui, RunSettings settings)
	{
		settings.EndLevels = Number(
			gui,
			"Levels",
			RuleNumbers.EndLevels,
			EndCount(settings.EndLevels),
			EndCount(Preset.EndLevels),
			_endCounts,
			count => count.ToString(),
			"The hunt ends after this many levels, taken or skipped."
		);
		settings.EndCountsBroken = Choice(
			gui,
			"Broken Levels",
			settings.EndCountsBroken,
			Preset.EndCountsBroken,
			_yesNo,
			counted => counted ? "Include" : "Exclude",
			"Exclude: a broken level does not count. Include: a level you report as broken " +
			"counts too. One that ATH writes off by itself, Autobroken, never counts."
		);
	}

	/// <summary>The ends as checkboxes, as they go together, and under them No Limit, which clears them all.</summary>
	private static void DrawEnds(ImGui gui, RunSettings setup)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect label = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect ends);
		ImRect second = UiMetrics.ButtonRow(gui);
		ImRect or = second.TakeLeft(UiMetrics.LabelWidth(second.W), out ImRect endless);

		UiText.Left(gui, "Hunt Ends After", Color.Style.Text.Muted, label);
		UiText.Left(gui, "or", Color.Style.Text.Muted, or);

		for (int index = 0; index < _huntEnds.Length; index++)
		{
			DrawEndBox(gui, UiWidgets.Column(gui, ends, index, _huntEnds.Length), setup, _huntEnds[index], _endDescription);
		}

		DrawEndBox(gui, UiWidgets.Column(gui, endless, 0, _huntEnds.Length), setup, HuntEnd.Never, _endlessDescription);
		UiText.Paragraph(gui, _endHint, Color.Style.Text.Muted);
	}

	/// <summary>The free skips the hunt starts with, and the medal under the target that earns the Consolation Skip.</summary>
	private static void DrawFreeSkips(ImGui gui, RunSettings settings)
	{
		int goal = RunSettings.LadderIndex(settings.Goal);
		List<int> steps = Enumerable.Range(0, RunSettings.Ladder.Length - goal).ToList();
		string skips = UiCardText.Plain(string.Join(" ", GamemodeRules.Skips(settings)));

		settings.FreeSkips = Number(
			gui,
			"Free Skips",
			RuleNumbers.FreeSkips,
			settings.FreeSkips,
			Preset.FreeSkips,
			RuleCode.FreeSkipCounts,
			count => count.ToString(),
			$"{FreeSkipsNote} {skips}"
		);
		DrawRows(gui, settings, steps.Count > 1, rules => DrawConsolation(gui, rules, steps, skips));
	}

	/// <summary>Cards in rows of <paramref name="columns" />, each drawn by <paramref name="card" />.</summary>
	/// <returns>True when any card returned true.</returns>
	private static bool DrawGrid<T>(ImGui gui, IReadOnlyList<T> items, float height, int columns, Func<ImRect, T, bool> card)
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

	/// <summary>The symbol of a group's first preset. Every multiplayer group has the same, one still without presets too.</summary>
	private static void DrawGroupSymbol(ImGui gui, ImRect square, Color32 colour, GamemodeGroup group)
	{
		if (group.Multiplayer)
		{
			UiIcons.Draw(gui, square, UiIcon.People, colour);
			return;
		}

		DrawModeSymbol(gui, square, colour, group.Variants[0]);
	}

	/// <summary>When the host can skip without a vote, as far as the other rules leave a choice.</summary>
	private static void DrawHostSkip(ImGui gui, RunSettings settings)
	{
		List<HostSkip> options = _hostSkips.Where(skip => HasHostSkip(settings, skip)).ToList();

		settings.HostSkip = options.Contains(settings.HostSkip) ? settings.HostSkip : HostSkip.OutsideSnipe;

		if (options.Count == 1)
		{
			return;
		}

		Section(gui, "HOST SKIP");
		settings.HostSkip = Choice(
			gui,
			"Host Skips Alone",
			settings.HostSkip,
			options.Contains(Preset.HostSkip) ? Preset.HostSkip : HostSkip.OutsideSnipe,
			options,
			skip => HostSkipName(settings, skip),
			"Whether the host can skip a level without a vote. Never: the host has one vote like everyone else. Broken always " +
			"stays the host's decision."
		);
	}

	private static void DrawLevelCap(ImGui gui, RunSettings settings)
	{
		settings.LevelMinutes = Number(
			gui,
			"Level Time Cap",
			RuleNumbers.LevelTimeCap,
			settings.LevelMinutes,
			Preset.LevelMinutes,
			RuleCode.QuotaMinutes,
			minutes => minutes == 0 ? "No cap" : MinutesName(minutes),
			"The longest a level runs while the quota is not met. Leaving a level nobody took costs what a skip costs. No cap " +
			"waits for the quota."
		);
	}

	private static void DrawLevelTime(ImGui gui, RunSettings settings)
	{
		int minutes = settings.LevelMinutes > 0 ? settings.LevelMinutes : Preset.LevelMinutes;

		settings.LevelMinutes = Number(
			gui,
			"Level Time",
			RuleNumbers.LevelTime,
			minutes,
			Preset.LevelMinutes,
			RuleCode.LevelMinutes,
			MinutesName,
			"How long every level runs, medal or not."
		);
	}

	/// <summary>One lobby for everyone, or one for each player, which is a duel.</summary>
	private static void DrawLobbyType(ImGui gui, RunSettings settings)
	{
		Section(gui, "LOBBY");
		settings.Duel = Choice(
			gui,
			"Lobby",
			settings.Duel,
			Preset.Duel,
			_players,
			duel => duel ? "Multi Lobby" : "Single Lobby",
			"Single Lobby: everyone races in the lobby you host, and only you need the mod. Multi Lobby: a duel, each of " +
			"you in a lobby of your own on the same levels, and both need this version of ATH."
		);
		settings.Multiplayer = !settings.Duel;
	}

	/// <summary>The medal that takes a level, and how many attempts it gives.</summary>
	private static void DrawMedal(ImGui gui, RunSettings setup)
	{
		DrawRows(gui, setup, !setup.Multiplayer, rules => DrawRandomTargets(gui, rules));
		DrawRows(
			gui,
			setup,
			!setup.HuntsRandomTargets,
			rules => rules.SetGoal(
				Choice(
					gui,
					"Target",
					rules.Goal,
					Preset.Goal,
					RunSettings.Ladder,
					MedalChoiceName,
					MedalPicture,
					GamemodeRules.Goal(rules)
				)
			)
		);

		DrawRows(
			gui,
			setup,
			setup.MayLackRecord && WithoutRecordChoices(setup).Count > 1,
			rules => DrawWithoutRecord(gui, rules)
		);
		DrawUnchartedNote(gui, setup);
		DrawRows(
			gui,
			setup,
			setup.Goal != HuntMedal.AnyTime,
			rules => rules.TiesCount = Choice(
				gui,
				"Ties",
				rules.TiesCount,
				Preset.TiesCount,
				_yesNo,
				count => count ? "Count" : "Don't count",
				"Count: a time equal to the target takes it too. Don't count: only a faster time does."
			)
		);
		DrawRows(gui, setup, !setup.Multiplayer, rules => DrawAttempts(gui, rules));
		DrawRows(
			gui,
			setup,
			!setup.Multiplayer,
			rules => rules.MinutesPerLevel = Number(
				gui,
				"Time per Level",
				RuleNumbers.MinutesPerLevel,
				rules.MinutesPerLevel,
				Preset.MinutesPerLevel,
				_levelLimits,
				minutes => minutes == 0 ? "Unlimited" : MinutesName(minutes),
				"How long you can drive a level before it is lost. When the time is up, you may still finish your attempt while the " +
				"target is in reach."
			)
		);
	}

	/// <summary>
	///     The mode's icon. A mode without one shows Yannic's eyes when attempts are limited, the game's first coin on
	///     a playlist, its second on levels without a record, the cherry red medal when every target buys time, and
	///     the medal it hunts otherwise.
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

		if (settings.AttemptLimit > 0)
		{
			UiWidgets.Medal(gui, square, medals.YannicEyes, colour);
			return;
		}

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

	/// <summary>Who gets into the lobby, its teams and when it moves on, with what each way of moving on needs.</summary>
	private static void DrawMultiplayer(ImGui gui, RunSettings settings)
	{
		settings.Lobby = Choice(
			gui,
			"Access",
			settings.Lobby,
			Preset.Lobby,
			_lobbyKinds,
			kind => kind.ToString(),
			AccessNote(settings.Lobby)
		);
		gui.AddSpacing(UiMetrics.Gap(gui));
		UiFields.Resettable(
			gui,
			[Plugin.Instance.MyConfig.LobbyName],
			() => UiFields.Text(gui, "Lobby Name", Plugin.Instance.MyConfig.LobbyName)
		);
		Section(gui, "TEAMS");
		DrawTeams(gui, settings);
		Section(gui, "NEXT LEVEL");
		settings.Advance = Choice(
			gui,
			"Moves On By",
			settings.Advance,
			Preset.Advance,
			_advances,
			AdvanceName,
			AdvanceNote(settings.Advance)
		);
		DrawAdvance(gui, settings);
		Section(gui, "VOTE SKIP");
		DrawVoteSkip(gui, settings);
		DrawHostSkip(gui, settings);
	}

	/// <summary>The playlist in its own order, or shuffled anew for every run.</summary>
	private static void DrawOrder(ImGui gui, RunSettings setup)
	{
		setup.ShufflePlaylist = Choice(
			gui,
			"Order",
			setup.ShufflePlaylist,
			Preset.ShufflePlaylist,
			_yesNo,
			shuffled => shuffled ? "Random" : "Playlist order",
			"Playlist order: the levels come as the playlist lists them. Random: shuffled anew for every hunt."
		);
	}

	/// <summary>Start Hunt among the rows, for the controller only.</summary>
	private static bool DrawPadStart(ImGui gui, RunSettings setup)
	{
		gui.AddSpacing(UiMetrics.Gap(gui));

		return UiFocus.PadInUse && DrawStart(gui, UiMetrics.CardRow(gui, StartHeight(gui)), setup);
	}

	/// <summary>What a skip costs: a fixed time, and on top a medal's time on the level or a share of the clock.</summary>
	private static void DrawPenalty(ImGui gui, RunSettings settings)
	{
		string cost = UiCardText.Plain(string.Join(" ", GamemodeRules.Skips(settings)));

		settings.PenaltyTimeMs = Number(
			gui,
			"Skip Penalty",
			RuleNumbers.Penalty,
			settings.PenaltyTimeMs / 1000,
			TimedPreset.PenaltyTimeMs / 1000,
			RuleCode.PenaltySeconds,
			seconds => seconds == 0 ? "None" : SecondsName(seconds),
			$"{PenaltyNote} {cost}"
		) * 1000;
		settings.PenaltyExtra = Choice(
			gui,
			"Extra Penalty",
			settings.PenaltyExtra,
			Preset.PenaltyExtra,
			_penaltyExtras,
			ExtraName,
			"What a skip costs on top of the Skip Penalty. Medal time: a medal's time on that level. % of time " +
			"left: a share of what the clock has left. % of time passed: a share of the time the hunt has run so far, " +
			$"so skips get dearer the longer you last. {cost}"
		);
		DrawRows(
			gui,
			settings,
			settings.PenaltyExtra == PenaltyExtra.MedalTime,
			rules => rules.PenaltyMedal = Choice(
				gui,
				"Penalty Medal",
				rules.PenaltyMedal,
				Preset.PenaltyMedal,
				RunSettings.PenaltyMedals,
				MedalChoiceName,
				MedalPicture,
				"The medal whose time a skip costs."
			)
		);
		DrawRows(
			gui,
			settings,
			settings.PenaltyExtra is PenaltyExtra.TimeLeft or PenaltyExtra.TimePassed,
			rules => rules.PenaltyPercent = Number(
				gui,
				"Penalty Share",
				RuleNumbers.PenaltyOfTimeLeft,
				rules.PenaltyPercent,
				Preset.PenaltyPercent,
				_penaltyPercents,
				percent => $"{percent}%",
				"How much of that time a skip costs."
			)
		);
	}

	/// <summary>The order of a playlist, whether a level comes twice, and what comes after its last one.</summary>
	private static void DrawPlaylistRules(ImGui gui, RunSettings settings)
	{
		DrawOrder(gui, settings);
		DrawRepeats(gui, settings);
		settings.PlaylistEnd = FitsRepeats(settings, settings.PlaylistEnd) ? settings.PlaylistEnd : PlaylistEnd.EndHunt;
		settings.PlaylistEnd = Resettable(
			gui,
			settings.PlaylistEnd,
			Preset.PlaylistEnd,
			PlaylistEndName(Preset.PlaylistEnd),
			() => UiFields.Dropdown(
				gui,
				"Playlist End",
				settings.PlaylistEnd,
				_playlistEnds,
				PlaylistEndName,
				end => FitsRepeats(settings, end),
				$"{GamemodeRules.PlaylistThrough(settings)} The gray ones need Repeats."
			)
		);
	}

	/// <summary>What a row of the quick edit does, in place of the rules.</summary>
	private static void DrawPointed(ImGui gui, ImRect panel, string label, string description)
	{
		float pad = UiMetrics.Gap(gui);
		float text = gui.Style.Layout.TextSize;
		ImRect inner = panel.WithPadding(pad);
		float title = gui.GetRowHeight() * _codeRows;

		gui.Canvas.Rect(panel, Color.Style.Surface.Panel, pad * 0.5f);
		gui.Canvas.Rect(new ImRect(panel.X, panel.Top - 2f, panel.W, 2f), Color.Style.Action.Skip);
		UiText.Draw(
			gui,
			label.ToUpperInvariant(),
			Color.Style.Text.Strong,
			new ImRect(inner.X, inner.Top - title, inner.W, title),
			text * _codeSize,
			0f
		);
		UiText.Wrapped(
			gui,
			description,
			Color.Style.Text.Default,
			new ImRect(inner.X, inner.Y, inner.W, inner.H - title - pad),
			text
		);
	}

	private static void DrawPresetName(ImGui gui, GamemodeRegistry registry)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect label = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect value);

		UiText.Left(gui, "Your Preset", Color.Style.Text.Muted, label);
		UiText.Left(gui, registry.Selected.DisplayName, Color.Style.Text.Strong, value);
		UiFields.Describe(
			gui,
			row,
			"Your Preset",
			"The preset your gamemode starts from. Once you changed a rule, the arrow " + "puts every rule back to the preset's."
		);
	}

	/// <summary>The preset in use is checked in its group's color, the others are gray.</summary>
	/// <returns>True when this preset was picked.</returns>
	private static bool DrawPresetOption(ImGui gui, GamemodeRegistry registry, ImRect rect, Gamemode preset)
	{
		bool selected = preset == registry.InLobby(registry.Selected, LobbyKind.Public);
		Color32 accent = selected ? GroupAccent(registry, registry.GroupOf(preset)) : Color.Style.Action.Restart;

		UiFields.Describe(gui, rect, preset.DisplayName, preset.Description);

		if (!UiWidgets.IconButton(gui, rect, selected ? UiIcon.Check : UiIcon.Sliders, preset.DisplayName, accent))
		{
			return false;
		}

		registry.Pick(preset);

		return true;
	}

	/// <summary>The quota as a number of players or as a share of the lobby, one of the two.</summary>
	private static void DrawQuota(ImGui gui, RunSettings settings)
	{
		bool players = Choice(
			gui,
			"Quota Counts",
			settings.QuotaPlayers > 0,
			Preset.QuotaPlayers > 0,
			_yesNo,
			counted => counted ? "Players" : "Share",
			"Players: a number of players needs the medal. Share: a share of the lobby does."
		);

		DrawRows(
			gui,
			settings,
			!players,
			rules => rules.QuotaPercent = Number(
				gui,
				"Quota Share",
				RuleNumbers.QuotaShare,
				rules.QuotaPercent,
				Preset.QuotaPercent,
				RuleCode.QuotaPercents,
				percent => $"{percent}%",
				"The share of the lobby that needs the medal before the lobby moves on."
			)
		);
		DrawRows(
			gui,
			settings,
			!players,
			rules => rules.QuotaLeast = Number(
				gui,
				"Quota at Least",
				RuleNumbers.QuotaLeast,
				rules.QuotaLeast,
				Preset.QuotaLeast,
				_quotaLeast,
				count => count == 0 ? "No minimum" : $"{count} players",
				"The fewest players the share needs, so the level does not end too soon in a small lobby. In an even smaller one, " +
				"everyone does."
			)
		);
		DrawRows(
			gui,
			settings,
			players,
			rules => rules.QuotaPlayers = Number(
				gui,
				"Quota Players",
				RuleNumbers.QuotaPlayers,
				Math.Max(rules.QuotaPlayers, 1),
				Math.Max(Preset.QuotaPlayers, 1),
				RuleCode.QuotaPlayers,
				count => count.ToString(),
				"How many players need the medal before the lobby moves on. In a smaller lobby, everyone does."
			)
		);

		settings.QuotaPlayers = players ? Math.Max(settings.QuotaPlayers, 1) : 0;
	}

	private static void DrawRandomLevels(ImGui gui, RunSettings settings)
	{
		settings.Pool = Choice(
			gui,
			"Pool",
			settings.Pool,
			Preset.Pool,
			_pools,
			PoolName,
			UiCardText.Plain(GamemodeRules.Levels(settings))
		);
		DrawRows(
			gui,
			settings,
			settings.Pool == LevelPool.Unbeaten,
			rules => rules.UnbeatenMedal = Choice(
				gui,
				"Unbeaten Medal",
				rules.UnbeatenMedal,
				Preset.UnbeatenMedal,
				RunSettings.UnbeatenMedals,
				MedalChoiceName,
				MedalPicture,
				"The medal nobody has yet. The slower the medal, the rarer such a level."
			)
		);
		DrawRows(
			gui,
			settings,
			settings.Pool == LevelPool.Beaten,
			rules => rules.BeatenMedal = Choice(
				gui,
				"Beaten Medal",
				rules.BeatenMedal,
				Preset.BeatenMedal,
				RunSettings.BeatenMedals,
				MedalChoiceName,
				MedalPicture,
				"The medal somebody already has, so you know it can be done."
			)
		);
		DrawRows(gui, settings, settings.HasRecordRange, rules => DrawRecordRange(gui, rules));
		DrawRows(
			gui,
			settings,
			settings.HasRecordRange && !settings.Multiplayer,
			rules => rules.NewLevelsOnly = Choice(
				gui,
				"Levels You Know",
				rules.NewLevelsOnly,
				Preset.NewLevelsOnly,
				_yesNo,
				left => left ? "Left out" : "Included",
				"Left out: only levels you have no record on yet come up."
			)
		);
		DrawRows(
			gui,
			settings,
			settings.HasRecordRange && settings.MostRecords == 0,
			rules => rules.AdventureLevels = Choice(
				gui,
				"Adventure Levels",
				rules.AdventureLevels,
				Preset.AdventureLevels,
				_yesNo,
				included => included ? "Included" : "Left out",
				"Included: the game's own adventure levels come up between the workshop levels. Altered ones do not count."
			)
		);
		DrawRepeats(gui, settings);
		DrawRows(gui, settings, !settings.Multiplayer, rules => DrawRerolls(gui, rules));
	}

	/// <summary>Another target on every level. The hunt's own goes back to the author time, as it no longer counts.</summary>
	private static void DrawRandomTargets(ImGui gui, RunSettings setup)
	{
		bool random = Switch(
			gui,
			"Random Targets",
			setup.RandomTargets,
			Preset.RandomTargets,
			"Every level gets a random medal as its target, from bronze up to the world record."
		);

		if (random == setup.RandomTargets)
		{
			return;
		}

		setup.RandomTargets = random;
		setup.SetGoal(HuntMedal.Author);
	}

	/// <summary>The fewest and the most records of a level. The most is never under the fewest.</summary>
	private static void DrawRecordRange(ImGui gui, RunSettings settings)
	{
		settings.LeastRecords = Number(
			gui,
			"Least Records",
			RuleNumbers.LeastRecords,
			settings.LeastRecords,
			Preset.LeastRecords,
			_leastRecords,
			RecordsName,
			"How many records a level needs on GTR to come up. Many records mean a popular level. One player can have several."
		);

		int most = Number(
			gui,
			"Most Records",
			RuleNumbers.MostRecords,
			settings.MostRecords,
			Preset.MostRecords,
			_mostRecords,
			RecordsName,
			"How many records a level may have on GTR. Few records mean hardly anybody drove it."
		);

		settings.MostRecords = most == 0 ? 0 : Math.Max(most, settings.LeastRecords);
	}

	private static void DrawRepeats(ImGui gui, RunSettings settings)
	{
		settings.RejectDuplicateLevels = !Choice(
			gui,
			"Repeats",
			!settings.RejectDuplicateLevels,
			!Preset.RejectDuplicateLevels,
			_yesNo,
			allowed => allowed ? "Allowed" : "Never",
			"Allowed: a level may come up again in the same hunt. Never: every level of a hunt is " + "a new one."
		);
	}

	/// <summary>How often the ATH Intro Screen may draw another first level.</summary>
	private static void DrawRerolls(ImGui gui, RunSettings settings)
	{
		settings.Rerolls = Number(
			gui,
			"Rerolls",
			RuleNumbers.Rerolls,
			settings.Rerolls,
			Preset.Rerolls,
			RuleCode.RerollCounts,
			count => count == 0 ? "None" : count.ToString(),
			"How often the ATH Intro Screen lets you draw another first level. None: " +
			"the first level drawn is the one you play."
		);
	}

	/// <summary>The rows of a tab with room between them and the folder's edges.</summary>
	private static void DrawRoomy(ImGui gui, Action rows)
	{
		float edge = UiMetrics.Gap(gui);

		gui.BeginIndent();
		UiBlock.Draw(gui, gui.GetLayoutWidth() - edge, rows);
		gui.EndIndent();
		gui.AddLayoutRect(gui.GetLayoutWidth(), edge);
	}

	/// <summary>
	///     Rows that only count under other rules. While <paramref name="settable" /> is false they are left out, or
	///     with Show Disabled Settings shown gray, on a copy, so the setup stays as it is.
	/// </summary>
	private static void DrawRows(ImGui gui, RunSettings setup, bool settable, Action<RunSettings> rows)
	{
		if (settable)
		{
			rows(setup);
			return;
		}

		if (!Plugin.Instance.MyConfig.ShowDisabledSettings.Value)
		{
			return;
		}

		UiFields.BeginDisabled(gui, true);

		try
		{
			rows(setup.Copy());
		}
		finally
		{
			UiFields.EndDisabled(gui);
		}
	}

	/// <summary>The rules of the shown gamemode, their code over them.</summary>
	private static void DrawRules(ImGui gui, ImRect rules, ModeDetail shown)
	{
		float pad = UiMetrics.Gap(gui);

		gui.Canvas.Rect(rules, Color.Style.Surface.Panel, pad * 0.5f);

		ImRect inner = rules.WithPadding(pad);
		float code = gui.GetRowHeight() * _codeRows;

		UiText.Draw(
			gui,
			shown.Code,
			Color.Style.Text.Strong,
			new ImRect(inner.X, inner.Top - code, inner.W, code),
			gui.Style.Layout.TextSize * _codeSize,
			0f
		);
		RuleList.DrawFitted(gui, new ImRect(inner.X, inner.Y, inner.W, inner.H - code), shown.Rules, shown.Accent);
	}

	/// <summary>What a skip costs, and once it costs anything, the skips that do not.</summary>
	private static void DrawSkips(ImGui gui, RunSettings settings)
	{
		if (settings.Duel)
		{
			UiText.Paragraph(
				gui,
				"In a duel a skip never costs time, so both hunts end together. With Lives it costs a life.",
				Color.Style.Text.Muted
			);
			return;
		}

		if (!settings.Timed)
		{
			UiText.Paragraph(
				gui,
				"Without a time limit every skip is free. Turn on Time reached under Clock to give a skip a " + "cost.",
				Color.Style.Text.Muted
			);
		}

		DrawRows(gui, settings, settings.Timed, rules => DrawPenalty(gui, rules.Timed ? rules : ClockPreview(rules)));
		DrawRows(
			gui,
			settings,
			settings.SkipsCost,
			rules =>
			{
				Section(gui, "FREE SKIPS");
				DrawFreeSkips(gui, rules);
			}
		);
	}

	private static void DrawSnipe(ImGui gui, RunSettings settings)
	{
		settings.SnipeSeconds = Number(
			gui,
			"Snipe Window",
			RuleNumbers.SnipeWindow,
			settings.SnipeSeconds,
			Preset.SnipeSeconds,
			RuleCode.SnipeSeconds,
			seconds => seconds == 0 ? "First medal" : SecondsName(seconds),
			"How long the rest of the lobby has after the first medal on a level. At First " +
			"medal, the first medal ends the level."
		);
	}

	/// <summary>Start Hunt under the setup, gray with the reason while the setup cannot start.</summary>
	private static bool DrawStart(ImGui gui, ImRect start, RunSettings setup)
	{
		string blocker = Blocker(setup);

		if (blocker == null)
		{
			return UiHold.Button(
				gui,
				start,
				"Hold Start Hunt to start it",
				UiHold.StartSeconds,
				() => UiWidgets.PrimaryCard(gui, start, UiIcon.Play, "Start Hunt", StartCaption(setup), Color.Style.Action.Resume)
			);
		}

		UiWidgets.Card(gui, start, UiIcon.Play, "Start Hunt", blocker, Color.Style.Action.Resume, false);

		return false;
	}

	/// <summary>How many players each team takes, and what a place on a level scores.</summary>
	private static void DrawTeamRules(ImGui gui, RunSettings settings)
	{
		List<int> sizes = _teamSizes.Where(size => size > 0 || settings.Teams > 0).ToList();

		settings.TeamSize = sizes.Contains(settings.TeamSize) ? settings.TeamSize : 1;
		settings.TeamSize = Choice(
			gui,
			"Team Size",
			settings.TeamSize,
			sizes.Contains(Preset.TeamSize) ? Preset.TeamSize : 1,
			sizes,
			TeamSizeName,
			"Solo: every player for themselves. Any size: the players spread evenly over the teams. Whoever finds no place " +
			"can drive along, but their times do not count. In the ATH Lobby Setup you can move players to other teams."
		);
		settings.Points = Choice(
			gui,
			"Points",
			settings.Points,
			Preset.Points,
			_pointTables,
			PointTableName,
			PointTableNote(settings.Points)
		);
	}

	/// <summary>How many teams there are, and what counts once there are several.</summary>
	private static void DrawTeams(ImGui gui, RunSettings settings)
	{
		settings.Teams = Choice(
			gui,
			"Teams",
			settings.Teams,
			Preset.Teams,
			_teamCounts,
			TeamsName,
			"1 Team: the whole lobby hunts together, and one medal takes the level for everyone. More: they hunt against " +
			"each other for points. Any number: as many teams as the players fill."
		);
		DrawRows(gui, settings, settings.ScoresPoints, rules => DrawTeamRules(gui, rules));
	}

	/// <summary>The time limit, its overtime and what a medal puts back.</summary>
	private static void DrawTimeLimit(ImGui gui, RunSettings settings)
	{
		settings.DurationMs = Number(
			gui,
			"Time Limit",
			RuleNumbers.TimeLimit,
			settings.DurationMs / 60000,
			TimedPreset.DurationMs / 60000,
			RuleCode.ClockMinutes,
			MinutesName,
			TimeLimitNote
		) * 60000;
		settings.Overtime = Switch(gui, "Overtime", settings.Overtime, Preset.Overtime, OvertimeNote);
		settings.TargetBonusMs = Number(
			gui,
			"Time Gain",
			RuleNumbers.TimeGain,
			settings.TargetBonusMs / 1000,
			TimedPreset.TargetBonusMs / 1000,
			RuleCode.BonusSeconds,
			seconds => seconds == 0 ? "Off" : SecondsName(seconds),
			"The time a medal puts back on the clock, once a level."
		) * 1000;
		DrawRows(gui, settings, settings.TargetBonusMs > 0, rules => DrawBonus(gui, rules));
	}

	/// <summary>What the mode on the card can earn, on a panel of its own.</summary>
	private static void DrawTrophies(ImGui gui, ImRect panel, ModeDetail shown)
	{
		if (shown.Trophies.Count == 0)
		{
			return;
		}

		float pad = UiMetrics.Gap(gui);

		gui.Canvas.Rect(panel, Color.Style.Surface.Panel, pad * 0.5f);
		TrophyGrid.Draw(gui, panel.WithPadding(pad), shown.Trophies);
	}

	/// <summary>Says so when no level of the hunt can have the target, as the pool only has levels without records.</summary>
	private static void DrawUnchartedNote(ImGui gui, RunSettings setup)
	{
		if (!setup.HuntsRecord || setup.AnyTimeSetsRecord || !setup.RandomPlaylist || setup.Pool != LevelPool.NoRecords)
		{
			return;
		}

		UiText.Paragraph(
			gui,
			$"No level of the pool {PoolName(setup.Pool)} has a {setup.GoalName} yet: you hunt the author times.",
			Color.Style.Status.Warning
		);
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

		Section(gui, "ATH HUNT DETECTED");
		UiText.Paragraph(gui, services.Snapshots.Summary(services.Gamemodes), Color.Style.Text.Muted);

		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect end = UiWidgets.Column(gui, row, 0, 3);
		ImRect trash = UiWidgets.Column(gui, row, 1, 3);
		ImRect resume = UiWidgets.Column(gui, row, 2, 3);

		if (UiHold.Button(
			    gui,
			    end,
			    "Hold End Hunt to end the hunt",
			    () => UiWidgets.IconButton(gui, end, UiIcon.Stop, "End Hunt", Color.Style.Action.Stop)
		    ))
		{
			RunArchive.SaveAbandoned(services);
		}

		if (UiHold.Button(
			    gui,
			    trash,
			    "Hold Delete Hunt to throw the hunt away: no History, no trophies, no stats",
			    () => UiWidgets.IconButton(gui, trash, UiIcon.Trash, "Delete Hunt", Color.Style.Action.Stop)
		    ))
		{
			RunArchive.Trash(services);
		}

		if (UiHold.Button(
			    gui,
			    resume,
			    "Hold Resume Hunt to resume the hunt",
			    UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, resume, UiIcon.Play, "Resume Hunt", Color.Style.Action.Resume)
		    ))
		{
			AthRequests.Resume();
		}

		gui.AddSpacing();
	}

	private static void DrawVoteLimits(ImGui gui, RunSettings settings)
	{
		DrawRows(
			gui,
			settings,
			settings.HasSnipe,
			rules => rules.VoteSkipInSnipe = Choice(
				gui,
				"During a Snipe",
				rules.VoteSkipInSnipe,
				Preset.VoteSkipInSnipe,
				_yesNo,
				allowed => allowed ? "Allowed" : "Forbidden",
				"Forbidden: once the first medal has started the countdown, nobody can vote the level away from who still " +
				"tries to snipe it."
			)
		);
		DrawRows(
			gui,
			settings,
			settings.SkipsCost,
			rules => rules.VoteSkipForPenalty = Choice(
				gui,
				"Penalty Skips",
				rules.VoteSkipForPenalty,
				Preset.VoteSkipForPenalty,
				_yesNo,
				allowed => allowed ? "Allowed" : "Forbidden",
				"Forbidden: the lobby can only vote while the skip is free. Then a vote never takes time off the clock."
			)
		);
		settings.VoteSkipMinutes = Number(
			gui,
			"Votes Open After",
			RuleNumbers.VoteSkipMinutes,
			settings.VoteSkipMinutes,
			Preset.VoteSkipMinutes,
			_voteMinutes,
			minutes => minutes == 0 ? "At once" : MinutesName(minutes),
			"How long every level runs before the lobby can vote it away."
		);
		SettingsRows.DrawVotesNeeded(gui, Plugin.Instance.MyConfig);
	}

	/// <summary>Whether the lobby can vote a level away, when it cannot, and how many votes it takes.</summary>
	private static void DrawVoteSkip(ImGui gui, RunSettings settings)
	{
		if (!Plugin.Instance.MyConfig.EnableVoteSkip.Value)
		{
			UiText.Paragraph(
				gui,
				"Enable Vote Skip is off in the settings: ATH leaves the lobby's vote skip as it is.",
				Color.Style.Text.Muted
			);
			return;
		}

		settings.VoteSkip = Switch(
			gui,
			"Vote Skip",
			settings.VoteSkip,
			Preset.VoteSkip,
			"Whether the lobby can vote a level away. Disabled: only the host skips."
		);
		DrawRows(gui, settings, settings.VoteSkip, rules => DrawVoteLimits(gui, rules));
	}

	/// <summary>What a level without the record the goal needs is played for.</summary>
	private static void DrawWithoutRecord(ImGui gui, RunSettings settings)
	{
		string medal = settings.HuntsRecord ? MedalChoiceName(settings.Goal) : "Record";
		List<WithoutRecord> choices = WithoutRecordChoices(settings);
		WithoutRecord shown = choices.Contains(settings.WithoutRecord) ? settings.WithoutRecord : WithoutRecord.BeatAuthor;
		WithoutRecord picked = Choice(
			gui,
			$"If No {medal}",
			shown,
			Preset.WithoutRecord,
			choices,
			WithoutRecordName,
			"What happens on a level where GTR has no WR, Apex or Expert, because nobody or too few have a record on it. " +
			"Beat AT: you hunt its author time instead. Set Any Time, for WR only: any finish takes the level, as it is the " +
			"first record. Skip Level: only levels that have the medal come up."
		);

		if (picked == shown)
		{
			return;
		}

		settings.WithoutRecord = picked;
	}

	/// <summary>The count that ends the hunt, or while it is off the one it starts with.</summary>
	private static int EndCount(int count)
	{
		return count > 0 ? count : _endCountStart;
	}

	private static string EndName(HuntEnd end)
	{
		return end switch
		{
			HuntEnd.Time => "Time reached",
			HuntEnd.Medals => "X Medals",
			HuntEnd.Levels => "X Levels",
			_ => "No Limit",
		};
	}

	/// <summary>The ends that are switched on: "Time reached, X Medals".</summary>
	private static string EndNames(RunSettings setup)
	{
		HuntEnd[] on = _huntEnds.Where(end => Ends(setup, end)).ToArray();

		return on.Length == 0 ? EndName(HuntEnd.Never) : string.Join(", ", on.Select(EndName));
	}

	/// <summary>Whether the end is switched on. Never is, while nothing else is.</summary>
	private static bool Ends(RunSettings setup, HuntEnd end)
	{
		return end switch
		{
			HuntEnd.Medals => setup.EndTargets > 0,
			HuntEnd.Levels => setup.EndLevels > 0,
			HuntEnd.Time => setup.Timed,
			_ => setup.EndTargets == 0 && setup.EndLevels == 0 && !setup.Timed,
		};
	}

	private static string ExtraName(PenaltyExtra extra)
	{
		return extra switch
		{
			PenaltyExtra.MedalTime => "Medal time",
			PenaltyExtra.TimeLeft => "% of time left",
			PenaltyExtra.TimePassed => "% of time passed",
			_ => "None",
		};
	}

	/// <summary>A playlist that plays its levels again only fits a hunt with repeats.</summary>
	private static bool FitsRepeats(RunSettings settings, PlaylistEnd end)
	{
		return !settings.RejectDuplicateLevels || end is not (PlaylistEnd.StartOver or PlaylistEnd.Missed);
	}

	/// <summary>The main hunt wears the author purple, every other group the one accent of the page.</summary>
	private static Color32 GroupAccent(GamemodeRegistry registry, GamemodeGroup group)
	{
		return ReferenceEquals(group, registry.Groups[0]) ? Color.Zeepkist.Medal.Author : Color.Style.Action.Skip;
	}

	private static bool HasHostSkip(RunSettings settings, HostSkip skip)
	{
		return skip switch
		{
			HostSkip.Always => settings.HasSnipe,
			HostSkip.ByVote => settings.VoteSkip,
			_ => true,
		};
	}

	/// <summary>A big title in a tab with a line under it, for what the rows after it have in common.</summary>
	private static void Headline(ImGui gui, string title, string note)
	{
		gui.AddSpacing(UiMetrics.Gap(gui) * 2f);
		UiText.Draw(
			gui,
			title,
			Color.Style.Text.Strong,
			UiMetrics.Row(gui, _headlineSize),
			gui.Style.Layout.TextSize * _headlineSize,
			0f
		);
		UiText.Paragraph(gui, note, Color.Style.Text.Muted);
	}

	/// <summary>
	///     A gamemode starts only once held, so a stray click cannot. A click keeps its card, so only a short A says how to go
	///     on. A playlist one then asks for its playlist.
	/// </summary>
	private static bool HoldToStart(ImGui gui, ImRect rect, uint id, CardState state, string name)
	{
		string hint = UiFocus.Active ? $"Hold {name} to start it, or go right to its Play" : null;

		UiHold.Mention($"Hold {name}", !UiFocus.PadInUse && rect.Contains(gui.Input.MousePosition));

		return UiHold.Track(gui, rect, id, state == CardState.Pressed, hint, UiHold.StartSeconds);
	}

	/// <summary>
	///     Singleplayer wears the author purple of the hunt the mod is named for, the others the page's accent.
	/// </summary>
	private static Color32 KindAccent(PlayKind kind)
	{
		return kind switch
		{
			PlayKind.Singleplayer => Color.Zeepkist.Medal.Author,
			_ => Color.Style.Action.Skip,
		};
	}

	/// <summary>What the kinds' card says, with the mod's picture for the hunts of your own.</summary>
	private static ModeDetail KindDetail(ImGui gui, GamemodeRegistry registry, PlayKind kind)
	{
		switch (kind)
		{
			case PlayKind.Multiplayer:
				return new ModeDetail(
					KindKey(kind),
					KindName(kind),
					_multiplayerDescription,
					null,
					KindAccent(kind),
					(square, colour) => UiIcons.Draw(gui, square, UiIcon.People, colour)
				);
			case PlayKind.Custom:
				return new ModeDetail(
					KindKey(kind),
					KindName(kind),
					_customDescription,
					null,
					KindAccent(kind),
					SlidersSymbol(gui)
				);
			default:
				ModeDetail detail = new(
					KindKey(kind),
					KindName(kind),
					_singleplayerDescription,
					null,
					KindAccent(kind),
					(square, colour) => DrawModeSymbol(gui, square, colour, registry.Groups[0].Variants[0])
				);

				detail.Picture = Plugin.Instance.Services.Thumbnail.Texture;

				return detail;
		}
	}

	private static string KindKey(PlayKind kind)
	{
		return $"kind:{kind}";
	}

	private static string KindName(PlayKind kind)
	{
		return kind switch
		{
			PlayKind.Multiplayer => "Multiplayer",
			PlayKind.Custom => "Custom Gamemodes",
			_ => "Singleplayer",
		};
	}

	/// <summary>A slider over the steps, whose number can also be typed, with a reset button.</summary>
	private static int Number(
		ImGui gui,
		string label,
		RuleNumber number,
		int value,
		int preset,
		IReadOnlyList<int> steps,
		Func<int, string> name,
		string description
	)
	{
		return Resettable(
			gui,
			value,
			preset,
			name(preset),
			() => UiFields.Steps(gui, label, value, steps, number.Most, name, $"{description} {number.TypeHint}")
		);
	}

	private static string PasteNote(string copied)
	{
		if (copied == null)
		{
			return "Your clipboard holds no rule code. Copy one first, from a friend or from a shared gamemode.";
		}

		return $"Uses the rule code on your clipboard: {copied}.";
	}

	private static string PlaylistEndName(PlaylistEnd end)
	{
		return end switch
		{
			PlaylistEnd.StartOver => "Repeat playlist",
			PlaylistEnd.Missed => "Missed ones again",
			PlaylistEnd.RandomLevels => "Random levels",
			PlaylistEnd.AdventureLevels => "Adventure levels",
			_ => "Hunt ends",
		};
	}

	private static string PlaylistLabel(PlaylistSaveJSON playlist)
	{
		if (playlist == null)
		{
			return "Pick playlists or levels";
		}

		return $"Playlist: {playlist.name} ({playlist.levels.Count} {UiNumbers.Noun(playlist.levels.Count, "level")})";
	}

	private static string PointTableNote(PointTable table)
	{
		return table switch
		{
			PointTable.ByCount => "The fastest medal scores as many points as the level has medals, each place after " +
			                      "one less: a win in a full lobby is worth more.",
			_ => "10, 8, 6, 5, 4, 3, 2 for the fastest seven medals, then 1 each: a win is always worth the same.",
		};
	}

	/// <summary>A pressed end switches on or off. Never switches every other one off.</summary>
	private static void PressEnd(RunSettings setup, HuntEnd pressed)
	{
		switch (pressed)
		{
			case HuntEnd.Medals:
				setup.EndTargets = setup.EndTargets > 0 ? 0 : _endCountStart;
				break;
			case HuntEnd.Levels:
				setup.EndLevels = setup.EndLevels > 0 ? 0 : _endCountStart;
				break;
			case HuntEnd.Time:
				SetClock(setup, !setup.Timed);
				break;
			default:
				setup.EndTargets = 0;
				setup.EndLevels = 0;
				SetClock(setup, false);
				break;
		}
	}

	private static float QuickHeight(ImGui gui, ModeDetail shown)
	{
		return shown.Settings == null ? 0f : QuickSetup.Height(gui, shown.Settings);
	}

	/// <summary>The rules the clipboard's code stands for, or null when it holds no code.</summary>
	private static RunSettings ReadClipboard(GamemodeRegistry registry)
	{
		string copied = GUIUtility.systemCopyBuffer;

		if (copied == null || copied.Length > _longestCode)
		{
			return null;
		}

		return registry.ParseCode(copied);
	}

	private static string RecordsName(int records)
	{
		return records == 0 ? "Any" : records.ToString();
	}

	/// <summary>The lobby picked on one preset's card is the one the others start with too.</summary>
	private static void RememberLobby(GamemodeRegistry registry, ModeDetail shown)
	{
		if (!shown.Settings.Multiplayer || registry.All.All(preset => preset.Id != shown.Key))
		{
			return;
		}

		Plugin.Instance.MyConfig.HuntLobby.Value = shown.Settings.Lobby;
	}

	private static void ResetEnds(RunSettings setup)
	{
		setup.EndTargets = Preset.EndTargets;
		setup.EndLevels = Preset.EndLevels;

		if (setup.Timed == Preset.Timed)
		{
			return;
		}

		setup.DurationMs = Preset.DurationMs;
		setup.PenaltyTimeMs = Preset.PenaltyTimeMs;
	}

	/// <summary>
	///     A row with a button at its right that puts the value back to <paramref name="preset" />, while it differs.
	/// </summary>
	/// <returns>The value after this frame.</returns>
	private static T Resettable<T>(ImGui gui, T value, T preset, string standard, Func<T> draw)
	{
		T drawn = value;
		bool reset = ChangeableRow(gui, !Equals(value, preset), standard, () => drawn = draw());

		return reset ? preset : drawn;
	}

	/// <summary>A row under some room, with a reset button at its right while it is <paramref name="changed" />.</summary>
	private static bool RoomyRow(ImGui gui, bool changed, Action draw)
	{
		gui.AddSpacing(UiMetrics.Gap(gui));

		return UiFields.Resettable(gui, changed, draw);
	}

	/// <summary>
	///     Why no hunt can start right now, whatever its playlist, or null. A run left behind holds back every new
	///     hunt. Without Steam or Zeepkist's server there is no Zeepkist Online to hunt in, and without GTR no
	///     levels picked by their records. Both servers only count as down once every retry failed.
	/// </summary>
	private static string RunBlocker(RunSettings setup)
	{
		ModServices services = Plugin.Instance.Services;

		if (services.SoloRun != null || StateMasterCommunityHunt.IsActive)
		{
			return "A hunt is already running.";
		}

		if (services.Snapshots.Saved != null)
		{
			return "Resume or end the hunt above first.";
		}

		if (Down(services.Health.Steam))
		{
			return "Steam is offline. A hunt needs Zeepkist Online, and that needs Steam.";
		}

		if (Down(services.Health.Zeepkist))
		{
			return "Zeepkist's server does not answer. Try again in a few minutes.";
		}

		if ((setup.DrawPool != LevelPool.Any || setup.LeavesOutUnrecorded) && Down(services.Health.GraphQl))
		{
			return "GTR is down. This hunt picks its levels by their records, which only GTR has.";
		}

		return null;
	}

	private static string SavedKey(string name)
	{
		return $"{_savedKey}:{name}";
	}

	/// <summary>A gap, then the section's title, so the section does not run into the one above it.</summary>
	private static void Section(ImGui gui, string title)
	{
		gui.AddSpacing(UiMetrics.Gap(gui) * 2f);
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), title);
	}

	/// <summary>A time limit switched on starts at the hour, with the Author Time Hunt's penalty.</summary>
	private static void SetClock(RunSettings setup, bool on)
	{
		setup.DurationMs = on ? _clockStartMs : 0;
		setup.PenaltyTimeMs = on ? _clockPenaltyMs : 0;
	}

	/// <summary>The symbol of a setup of the player's own.</summary>
	private static Action<ImRect, Color32> SlidersSymbol(ImGui gui)
	{
		return (square, colour) => UiIcons.Draw(gui, square, UiIcon.Sliders, colour);
	}

	private static string StartCaption(RunSettings setup)
	{
		Gamemode mode = Plugin.Instance.Services.Gamemodes.Current();

		if (setup.Multiplayer)
		{
			return $"{mode.DisplayName}: {GamemodeRules.Teams(setup)}, in the lobby you host or a new one.";
		}

		return $"{mode.DisplayName}: {mode.Tagline}";
	}

	private static float StartHeight(ImGui gui)
	{
		return UiMetrics.ButtonHeight(gui) * _startRows;
	}

	/// <summary>Who plays, then the rules that say something about this setup. The target stands over them.</summary>
	private static List<ReportRow> SummaryRows(RunSettings setup)
	{
		return [new ReportRow(RuleRows.PlayersLabel, SetupChanges.Players(setup)), .. RuleRows.Shown(setup)];
	}

	/// <summary>Enabled or Disabled, with a reset button.</summary>
	private static bool Switch(ImGui gui, string label, bool value, bool preset, string description)
	{
		return Resettable(
			gui,
			value,
			preset,
			preset ? "Enabled" : "Disabled",
			() => UiFields.Switch(gui, label, value, description)
		);
	}

	private static string TabName(SetupTab tab)
	{
		return tab == SetupTab.Save ? "Save & Play" : tab.ToString();
	}

	/// <summary>What a tab is for, on the card that always shows beside it.</summary>
	private static string TabNote(SetupTab tab)
	{
		return tab switch
		{
			SetupTab.Presets => "Presets are ready-made gamemodes. Pick one to start from, then change what you like on the " +
			                    "other tabs.",
			SetupTab.Lobby => "Who hunts: you alone or a whole lobby, in which teams, and when the lobby moves on.",
			SetupTab.Levels => "Which levels come up: random ones, or a playlist of yours.",
			SetupTab.Target => "The medal that wins a level.",
			SetupTab.Clock => "When the hunt ends, how its clock runs, and what stops it.",
			SetupTab.Skips => "Which skips are free, and what the others cost.",
			_ => "Keep your gamemode under a name, share its code, see what you changed, or start it right away.",
		};
	}

	private static string TeamSizeName(int size)
	{
		return size switch
		{
			0 => "Any size",
			1 => "Solo",
			_ => $"{size} players",
		};
	}

	private static string TeamsName(int teams)
	{
		return teams switch
		{
			0 => "Any number",
			1 => "1 Team",
			_ => $"{teams} Teams",
		};
	}

	/// <summary>Any time only stands in for a world record. A pool of levels without records has none to skip to.</summary>
	private static List<WithoutRecord> WithoutRecordChoices(RunSettings settings)
	{
		List<WithoutRecord> choices = [WithoutRecord.BeatAuthor];

		if (settings.Goal == HuntMedal.WorldRecord)
		{
			choices.Add(WithoutRecord.AnyTime);
		}

		if (!settings.RandomPlaylist || settings.Pool != LevelPool.NoRecords)
		{
			choices.Add(WithoutRecord.SkipLevel);
		}

		return choices;
	}

	private static string WithoutRecordName(WithoutRecord choice)
	{
		return choice switch
		{
			WithoutRecord.SkipLevel => "Skip Level",
			WithoutRecord.AnyTime => "Set Any Time",
			_ => "Beat AT",
		};
	}

	private void ApplyPlaylist(RunSettings setup)
	{
		PlaylistSaveJSON picked = Plugin.Instance.Services.PlaylistPicks.Picked();

		if (ReferenceEquals(picked, _appliedPlaylist))
		{
			return;
		}

		_appliedPlaylist = picked;
		setup.Playlist = picked == null ? [] : [.. picked.levels];
		setup.PlaylistName = picked?.name;
	}

	/// <summary>The categories of the picked kind: the groups of hunts of your own, or the multiplayer group.</summary>
	private List<(string Key, string Label, Color32 Accent)> Categories(GamemodeRegistry registry)
	{
		bool multiplayer = Kind(registry) == PlayKind.Multiplayer;

		return registry.Groups.Where(group => group.Multiplayer == multiplayer)
			.Select(group => (group.Id, group.Name, GroupAccent(registry, group)))
			.ToList();
	}

	/// <summary>The category picked last, else the group of the setup's preset if the kind has it, else its first.</summary>
	private string Category(GamemodeRegistry registry)
	{
		if (_category != null)
		{
			return _category;
		}

		List<(string Key, string Label, Color32 Accent)> categories = Categories(registry);
		Gamemode current = registry.Current();
		string preset = registry.All.Contains(current) ? registry.GroupOf(current).Id : null;

		_category = categories.Any(category => category.Key == preset) ? preset : categories[0].Key;

		return _category;
	}

	/// <summary>Picks a category, and the card describes it. None of its modes is lit until one is pointed at.</summary>
	private void Choose(ImGui gui, GamemodeRegistry registry, string key)
	{
		_category = key;
		_pinned = false;
		Show(CategoryKey(key), () => CategoryDetail(gui, registry, key));
	}

	/// <summary>Picks a kind: its categories show, the one fitting the setup selected, and the card describes it.</summary>
	private void ChooseKind(ImGui gui, GamemodeRegistry registry, PlayKind kind)
	{
		if (_kind != kind)
		{
			_kind = kind;
			_category = null;
		}

		_pinned = false;

		Show(KindKey(kind), () => KindDetail(gui, registry, kind));
	}

	/// <summary>The rule code on the clipboard, read again twice a second, or null when it holds none.</summary>
	private string ClipboardCode(GamemodeRegistry registry)
	{
		if (Time.unscaledTime < _clipboardCheckedAt + _clipboardCheckSeconds)
		{
			return _clipboardCode;
		}

		_clipboardCheckedAt = Time.unscaledTime;
		_clipboardCode = ReadClipboard(registry) == null ? null : GUIUtility.systemCopyBuffer.Trim();

		return _clipboardCode;
	}

	/// <summary>
	///     The rules at a glance and under them Start Hunt, on every tab. The controller's focus stays with the rows, so it
	///     has Start Hunt on the last tab instead, one LB from the first.
	/// </summary>
	private bool DrawAside(ImGui gui, GamemodeRegistry registry, Gamemode mode)
	{
		ImRect room = _setupPage.Below;
		bool start = false;

		if (!UiFocus.PadInUse)
		{
			ImRect button = new(room.X, room.Y, room.W, StartHeight(gui));

			start = DrawStart(gui, button, registry.Setup);
			room = new ImRect(
				room.X,
				button.Top + UiMetrics.Gap(gui),
				room.W,
				Mathf.Max(0f, room.Top - button.Top - UiMetrics.Gap(gui))
			);
		}

		_summary.Draw(
			gui,
			room,
			mode.DisplayName,
			registry.CodeOf(registry.Setup),
			registry.Setup,
			SummaryRows(registry.Setup),
			SetupChanges.Of(registry.Setup, Preset)
		);

		return start;
	}

	private void DrawCategories(
		ImGui gui,
		GamemodeRegistry registry,
		ImRect column,
		float row,
		List<(string Key, string Label, Color32 Accent)> categories
	)
	{
		UiColumn rows = new(column, row);

		foreach ((string key, string label, Color32 accent) in categories)
		{
			DrawCategory(gui, registry, column, rows.Row(1f), key, label, accent);
		}
	}

	/// <summary>A category. Under the pointer or the focus its modes show; A or right moves on to them.</summary>
	private void DrawCategory(
		ImGui gui,
		GamemodeRegistry registry,
		ImRect column,
		ImRect rect,
		string key,
		string label,
		Color32 accent
	)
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

		_refocusMode = registry.Groups.First(group => group.Id == key).Variants.Count > 0;
	}

	private void DrawCodeError(ImGui gui)
	{
		if (_codeError == null)
		{
			return;
		}

		UiText.Paragraph(gui, _codeError, Color.Style.Status.Bad);
	}

	/// <summary>
	///     The code field: it holds the setup's code with a check after it, until the player types over it. Next to it
	///     the buttons that use the typed code or paste one, under it the codes the typed one can grow into.
	/// </summary>
	private void DrawCodeInput(ImGui gui, GamemodeRegistry registry)
	{
		string code = registry.CodeOf(registry.Setup);

		FillCode(code);

		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect field = row.TakeLeft(
			row.W - row.H - gui.Style.Layout.InnerSpacing,
			gui.Style.Layout.InnerSpacing,
			out ImRect mark
		);

		gui.AddSpacing(UiMetrics.Gap(gui));

		ImRect buttons = UiMetrics.ButtonRow(gui);

		UiFields.Describe(
			gui,
			row,
			"Rule Code",
			"Every setup has a code of five words, a multiplayer hunt one or two " +
			"more, and numbers you typed follow at the end, like -T47. Type or paste somebody's code to play " + "their rules."
		);
		gui.TextEdit(ref _typedCode, field, false);
		DrawCodeMark(gui, mark, registry);

		if (UiWidgets.IconButton(
			    gui,
			    UiWidgets.Column(gui, buttons, 0, 2),
			    UiIcon.Sliders,
			    "Apply This Code",
			    Color.Style.Action.Resume
		    ))
		{
			UseCode(registry);
		}

		DrawPaste(gui, registry, UiWidgets.Column(gui, buttons, 1, 2));
		DrawCompletions(gui, registry);
		DrawCodeError(gui);
	}

	/// <summary>A check while the field holds a rule code, the setup's own or any other.</summary>
	private void DrawCodeMark(ImGui gui, ImRect mark, GamemodeRegistry registry)
	{
		if (registry.ParseCode(_typedCode) == null)
		{
			return;
		}

		UiIcons.Draw(gui, mark, UiIcon.Check, Color.Style.Status.Good);
	}

	private void DrawCompletion(ImGui gui, ImRect rect, string completion, string label)
	{
		if (!UiWidgets.Button(gui, rect, label))
		{
			return;
		}

		_typedCode = completion;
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
			DrawCompletion(
				gui,
				UiWidgets.Column(gui, row, presets.Count + column, _modeColumns),
				words[column],
				Regex.Match(words[column], "[A-Z][a-z]*$").Value
			);
		}
	}

	/// <summary>Opens the setup. A step into the own gamemodes lands on it.</summary>
	private void DrawCreateRow(ImGui gui, ImRect column, ImRect rect)
	{
		CardState state = UiWidgets.MenuRow(gui, rect, _createLabel, Color.Style.Action.Resume, IsShown(_createKey), true);

		RefocusCategory(true, column);

		if (state == CardState.Idle)
		{
			return;
		}

		Show(_createKey, () => CreateDetail(gui));

		if (state != CardState.Pressed)
		{
			return;
		}

		OpenSetup(Plugin.Instance.Services.Gamemodes);
	}

	/// <summary>Create Gamemode, a line under it, then every gamemode the player saved.</summary>
	/// <returns>True when a held gamemode can start right away.</returns>
	private bool DrawCustomModes(ImGui gui, GamemodeRegistry registry, ImRect column, UiColumn rows)
	{
		DrawCreateRow(gui, column, rows.Row(1f));

		bool start = false;
		ImRect band = rows.Row(_ruleRows);

		gui.Canvas.Rect(new ImRect(band.X, band.Center.y - 1f, band.W, 2f), Color.Style.Text.Muted);

		foreach (SavedGamemode gamemode in Plugin.Instance.Services.SavedGamemodes.All)
		{
			start = DrawSavedRow(gui, registry, rows.Row(1f), gamemode) || start;
		}

		return start;
	}

	/// <summary>
	///     A kind. Under the pointer or the focus its categories show; A or right moves on to its selected one. B on
	///     a category comes back here.
	/// </summary>
	private void DrawKind(ImGui gui, GamemodeRegistry registry, ImRect column, ImRect rect, PlayKind kind)
	{
		bool selected = Kind(registry) == kind;
		CardState state = UiWidgets.MenuRow(gui, rect, KindName(kind), KindAccent(kind), selected, true);

		RefocusKind(selected, column);

		if (state == CardState.Idle)
		{
			return;
		}

		ChooseKind(gui, registry, kind);

		if (state != CardState.Pressed)
		{
			return;
		}

		_refocusCategory = true;
	}

	private void DrawKinds(ImGui gui, GamemodeRegistry registry, ImRect column, float row)
	{
		UiColumn rows = new(column, row);

		foreach (PlayKind kind in _kinds)
		{
			DrawKind(gui, registry, column, rows.Row(1f), kind);
		}
	}

	/// <summary>Levels: random ones from a pool, or a playlist in its order, with the rows of the chosen one.</summary>
	private void DrawLevels(ImGui gui, RunSettings setup)
	{
		setup.RandomPlaylist = Choice(
			gui,
			"Levels",
			setup.RandomPlaylist,
			Preset.RandomPlaylist,
			_yesNo,
			random => random ? "Random" : "Playlist",
			"Random: workshop levels drawn from a pool. Playlist: your saved playlists and single levels you picked."
		);

		if (!setup.RandomPlaylist)
		{
			ApplyPlaylist(setup);
		}

		DrawRows(gui, setup, setup.RandomPlaylist, rules => DrawRandomLevels(gui, rules));
		DrawRows(gui, setup, !setup.RandomPlaylist, rules => DrawPlaylistLevels(gui, rules));
	}

	/// <summary>The modes of the picked category, one row each.</summary>
	/// <returns>True when a held mode can start right away.</returns>
	private bool DrawModes(ImGui gui, GamemodeRegistry registry, UiColumn rows)
	{
		string category = Category(registry);

		bool start = false;
		GamemodeGroup shown = registry.Groups.First(group => group.Id == category);

		foreach (Gamemode preset in shown.Variants)
		{
			start = DrawPresetRow(gui, registry, rows.Row(1f), preset) || start;
		}

		foreach (string name in shown.ComingSoon)
		{
			DrawComingSoonRow(gui, rows.Row(1f), name);
		}

		return start;
	}

	/// <summary>
	///     Paste Code is green while the clipboard holds a rule code and gray while it does not, so nothing is pasted
	///     by mistake. A press reads the clipboard once more: what is no code only buzzes and says so.
	/// </summary>
	private void DrawPaste(ImGui gui, GamemodeRegistry registry, ImRect button)
	{
		string copied = ClipboardCode(registry);
		Color32 accent = copied == null ? Color.Style.Action.Restart : Color.Style.Action.Resume;

		UiFields.Describe(gui, button, "Paste Code", PasteNote(copied));

		if (!UiWidgets.IconButton(gui, button, UiIcon.Check, "Paste Code", accent))
		{
			return;
		}

		PasteCode(registry);
	}

	/// <summary>What the picked kind has: its categories and their modes, or right away the player's own gamemodes.</summary>
	/// <returns>True when a held mode can start right away.</returns>
	private bool DrawPicked(ImGui gui, GamemodeRegistry registry, ImRect categoryColumn, ImRect modeColumn, float row)
	{
		if (Kind(registry) == PlayKind.Custom)
		{
			return DrawCustomModes(gui, registry, categoryColumn, new UiColumn(categoryColumn, row));
		}

		DrawCategories(gui, registry, categoryColumn, row, Categories(registry));

		return DrawModes(gui, registry, new UiColumn(modeColumn, row));
	}

	/// <summary>
	///     Players: a hunt of your own, or one with others. For those the lobby type comes under it, and under that
	///     the rules of a lobby everyone shares.
	/// </summary>
	private void DrawPlayers(ImGui gui, RunSettings setup)
	{
		bool others = Choice(
			gui,
			"Players",
			setup.HasOthers,
			Preset.HasOthers,
			_players,
			multiplayer => multiplayer ? "Multiplayer" : "Singleplayer",
			"Singleplayer: a hunt of your own, in a private lobby. Multiplayer: with others, in one lobby or in one for " +
			"each of you."
		);

		setup.Multiplayer = others && !setup.Duel;
		setup.Duel = others && setup.Duel;
		DrawCommunityStop(gui);
		DrawRows(gui, setup, others, rules => DrawLobbyType(gui, rules));
		DrawRows(gui, setup, setup.Multiplayer, rules => DrawMultiplayer(gui, rules));
	}

	/// <summary>Which levels the hunt drives, as a button that opens the picker for others.</summary>
	private void DrawPlaylistButton(ImGui gui, PlaylistSaveJSON playlist)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		UiFields.Describe(gui, row, "Playlist", "The levels the hunt drives. Press it to pick playlists and single levels.");

		if (UiFields.Disabled)
		{
			UiWidgets.DisabledFace(gui, row);
			UiText.Centre(gui, PlaylistLabel(playlist), Color.Style.Text.Muted, row, gui.Style.Layout.TextSize);
			return;
		}

		if (!UiWidgets.IconButton(gui, row, UiIcon.Playlist, PlaylistLabel(playlist), Color.Style.Action.Skip))
		{
			return;
		}

		_playlists.Open();
		PickingPlaylist = true;
	}

	private void DrawPlaylistLevels(ImGui gui, RunSettings settings)
	{
		RoomyRow(gui, false, () => DrawPlaylistButton(gui, _appliedPlaylist));
		DrawPlaylistRules(gui, settings);
	}

	/// <returns>True when the levels were picked for a pressed playlist mode, which then starts.</returns>
	private bool DrawPlaylists(ImGui gui, RunSettings setup)
	{
		if (!_playlists.Draw(gui, () => DrawPlaylistRules(gui, setup), _startAfterPick))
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
	///     The preset the setup starts from, with a reset button that puts every rule back to the preset's, and what
	///     else it can start from: a rule code, a saved gamemode or another preset.
	/// </summary>
	private void DrawPresetList(ImGui gui, GamemodeRegistry registry)
	{
		Headline(gui, "Choose a Preset", "Point at one to read how it plays, click it to start from it.");

		if (RoomyRow(gui, !registry.Setup.SameRules(Preset), () => DrawPresetName(gui, registry)))
		{
			registry.Pick(registry.Selected);
		}

		foreach (GamemodeGroup group in registry.Groups.Where(group => group.Variants.Count > 0))
		{
			Section(gui, group.Name.ToUpperInvariant());
			RoomyRow(
				gui,
				false,
				() => DrawGrid(
					gui,
					group.Variants,
					UiMetrics.ButtonHeight(gui),
					_modeColumns,
					(rect, preset) => DrawPresetOption(gui, registry, rect, preset)
				)
			);
		}

		Headline(gui, "Or Use Your Own", "A gamemode you saved, or somebody's rule code.");
		DrawSavedList(gui, registry);
		Section(gui, "RULE CODE");
		RoomyRow(gui, false, () => DrawCodeInput(gui, registry));
	}

	/// <summary>A preset. Under the pointer or the focus the card shows it, a click keeps it there, a hold starts it.</summary>
	/// <returns>True when it was held and can start right away.</returns>
	private bool DrawPresetRow(ImGui gui, GamemodeRegistry registry, ImRect rect, Gamemode preset)
	{
		uint id = gui.GetNextControlId();
		CardState state = UiWidgets.MenuRow(
			gui,
			rect,
			preset.DisplayName,
			GroupAccent(registry, registry.GroupOf(preset)),
			IsShown(preset.Id),
			false
		);
		bool held = HoldToStart(gui, rect, id, state, preset.DisplayName);

		_focusPlay = UiFocus.AdvancedLast() || _focusPlay;
		RefocusMode();
		RefocusShown(preset.Id);

		if (state == CardState.Idle)
		{
			return false;
		}

		bool edits = AsksToEdit(gui, rect);

		ShowMode(preset.Id, held || edits || state == CardState.Pressed, () => PresetDetail(gui, registry, preset));

		return StartOrEdit(registry, held, edits);
	}

	/// <summary>
	///     The gamemodes as a console game lists them: the categories in one column, the modes of the one under the
	///     pointer or the focus in the next, under them the quick edit of the mode shown, and beside all of it what it is about.
	/// </summary>
	/// <returns>True when a held gamemode can start right away.</returns>
	private bool DrawPresets(ImGui gui, GamemodeRegistry registry)
	{
		float gap = UiMetrics.Gap(gui) * 2f;
		float row = gui.GetRowHeight() * _menuRowRows;
		float columns = row * RowCount(registry);
		float quick = QuickHeight(gui, Shown(gui, registry));
		float least = Mathf.Max(columns + gap + quick, gui.GetRowHeight() * (_cardRows + _rulesRows + _trophyRows) + gap * 2f);
		ImRect area = gui.AddLayoutRect(gui.GetLayoutWidth(), Mathf.Max(gui.GetLayoutHeight(), least));
		ImRect kindColumn = new(area.X, area.Y, area.W * _kindShare, area.H);
		ImRect categoryColumn = new(kindColumn.Right + gap, area.Y, area.W * _categoryShare, area.H);
		ImRect modeColumn = new(categoryColumn.Right + gap, area.Y, area.W * _modeShare, area.H);
		ImRect island = new(modeColumn.Right + gap, area.Y, area.Right - modeColumn.Right - gap, area.H);

		DrawKinds(gui, registry, kindColumn, row);

		bool start = DrawPicked(gui, registry, categoryColumn, modeColumn, row);
		ModeDetail shown = Shown(gui, registry);

		_categoryColumn = categoryColumn;
		_modeColumn = modeColumn;
		_quickArea = new ImRect(area.X, area.Top - columns - gap - quick, modeColumn.Right - area.X, quick);
		start = DrawQuickEdit(gui, registry, _quickArea, shown) || start;
		DrawAbout(gui, island, shown, gap);

		return start;
	}

	/// <summary>The quick edit of the shown gamemode with Advanced Edits and Play, as wide as the columns over it.</summary>
	/// <returns>True when Play was pressed and the hunt can start right away.</returns>
	private bool DrawQuickEdit(ImGui gui, GamemodeRegistry registry, ImRect area, ModeDetail shown)
	{
		UiFields.Pointed = null;

		if (shown.Settings == null)
		{
			_focusPlay = false;
			return false;
		}

		QuickAction action = QuickSetup.Draw(gui, area, shown, RunBlocker(shown.Settings) == null, _focusPlay);

		_focusPlay = false;
		shown.Follow();
		RememberLobby(registry, shown);

		return StartOrEdit(registry, action == QuickAction.Play, action == QuickAction.EditAll);
	}

	/// <summary>What the setup is saved as, and its code to share.</summary>
	private void DrawSave(ImGui gui, GamemodeRegistry registry)
	{
		RoomyRow(gui, false, () => DrawSaving(gui, registry));
		RoomyRow(gui, false, () => DrawCopyCode(gui, registry.CodeOf(registry.Setup)));
		DrawChanges(gui, registry);
	}

	private void DrawSavePrompt(ImGui gui, GamemodeRegistry registry)
	{
		switch (_savePrompt.Draw(gui))
		{
			case SaveAnswer.Save when SaveSetup(registry, _savePrompt.Name):
				_savePrompt.Leave();
				break;
			case SaveAnswer.Discard:
				_unsavedCode = registry.CodeOf(registry.Setup);
				_savePrompt.Leave();
				break;
			case SaveAnswer.KeepEditing:
				_savePrompt.Close();
				break;
		}
	}

	/// <summary>Every saved setup as a row to load or delete it. Nothing while there is none.</summary>
	private void DrawSavedList(ImGui gui, GamemodeRegistry registry)
	{
		List<SavedGamemode> saved = Plugin.Instance.Services.SavedGamemodes.All.ToList();

		if (saved.Count == 0)
		{
			return;
		}

		Section(gui, "YOUR GAMEMODES");

		foreach (SavedGamemode gamemode in saved)
		{
			RoomyRow(gui, false, () => DrawSavedRow(gui, registry, gamemode));
		}
	}

	/// <summary>A saved setup. Under the pointer or the focus the card shows its code and rules, a hold starts it.</summary>
	/// <returns>True when it was held and can start right away.</returns>
	private bool DrawSavedRow(ImGui gui, GamemodeRegistry registry, ImRect rect, SavedGamemode gamemode)
	{
		string key = SavedKey(gamemode.Name);
		uint id = gui.GetNextControlId();
		CardState state = UiWidgets.MenuRow(gui, rect, gamemode.Name, Color.Style.Action.Skip, IsShown(key), false);
		bool held = HoldToStart(gui, rect, id, state, gamemode.Name);

		_focusPlay = UiFocus.AdvancedLast() || _focusPlay;
		RefocusShown(key);
		DrawBrokenMark(gui, rect, registry, gamemode);

		if (state == CardState.Idle)
		{
			return false;
		}

		bool edits = AsksToEdit(gui, rect);

		ShowMode(key, held || edits || state == CardState.Pressed, () => SavedDetail(gui, registry, gamemode));

		return StartOrEdit(registry, held, edits);
	}

	/// <summary>A saved setup: its name to load it, and a button that deletes it. The card shows its code.</summary>
	private void DrawSavedRow(ImGui gui, GamemodeRegistry registry, SavedGamemode gamemode)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect load = row.TakeLeft(
			row.W - row.H - gui.Style.Layout.InnerSpacing,
			gui.Style.Layout.InnerSpacing,
			out ImRect delete
		);

		bool broken = registry.ParseCode(gamemode.Code) == null;

		UiFields.Describe(gui, load, gamemode.Name, $"Loads this gamemode's rules into the setup: {gamemode.Code}.");
		UiFields.Describe(gui, delete, gamemode.Name, "Deletes this gamemode.");

		if (UiWidgets.IconButton(
			    gui,
			    load,
			    broken ? UiIcon.Warning : UiIcon.Sliders,
			    gamemode.Name,
			    broken ? Color.Style.Status.Bad : Color.Style.Action.Skip
		    ))
		{
			Load(registry, gamemode);
		}

		if (!UiWidgets.GlyphButton(gui, delete, UiIcon.Trash, Color.Style.Action.Stop, true))
		{
			return;
		}

		Plugin.Instance.Services.SavedGamemodes.Delete(gamemode);
		ForgetCard(gamemode.Name);
		FrogNotification.Success($"Deleted {gamemode.Name}");
	}

	/// <summary>A name and Save.</summary>
	private void DrawSaving(ImGui gui, GamemodeRegistry registry)
	{
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect label = row.TakeLeft(UiMetrics.LabelWidth(row.W), out ImRect rest);
		ImRect field = UiWidgets.Column(gui, rest, 0, 2);
		ImRect button = UiWidgets.Column(gui, rest, 1, 2);

		UiText.Left(gui, "Save as", Color.Style.Text.Muted, label);
		UiFields.Describe(
			gui,
			row,
			"Save as",
			"Saves the setup under this name in Custom Gamemodes, to start it again " +
			"from the gamemodes. The Presets tab loads its rules back into the setup."
		);
		gui.TextEdit(ref _saveName, field, false);

		if (UiWidgets.IconButton(gui, button, UiIcon.Check, "Save", Color.Style.Action.Resume))
		{
			SaveSetup(registry, _saveName);
		}
	}

	/// <summary>
	///     The setup: the rules in a folder with a tab for each step, saving and sharing on the last one, with Start
	///     Hunt under it. Any change makes it custom, unless it lands on the rules of another preset.
	/// </summary>
	/// <returns>True when Start Hunt was held and the hunt can start.</returns>
	private bool DrawSetup(ImGui gui, GamemodeRegistry registry)
	{
		_setupTabBar.Begin(gui);
		DrawUnfinishedRun(gui);
		DrawRoomy(gui, () => DrawSetupTab(gui, registry));
		_setupTabBar.End(gui);

		if (_setupTab != SetupTab.Save)
		{
			return false;
		}

		bool start = DrawPadStart(gui, registry.Setup);

		EligibleTrophies.Draw(gui, registry.Setup, _setupTrophyColumns);

		return start;
	}

	/// <summary>What stays over the setup while it scrolls: the tools and the tabs.</summary>
	private void DrawSetupHeader(ImGui gui)
	{
		FollowChanges(gui);
		DrawSetupTools(gui);

		SetupTab open = _setupTab;
		RunSettings setup = Plugin.Instance.Services.Gamemodes.Setup;
		List<SetupTab> changed = SetupChanges.Of(setup, Preset).Select(change => SetupChanges.TabOf(change.Label)).ToList();

		_setupTab = _setupTabBar.Bar(gui, _setupTabs, open, TabName, changed.Contains);

		if (_setupTab == open)
		{
			return;
		}

		_history.Settle();
		_setupPage.Forget();
	}

	private void DrawSetupTab(ImGui gui, GamemodeRegistry registry)
	{
		RunSettings setup = registry.Setup;

		switch (_setupTab)
		{
			case SetupTab.Presets:
				DrawPresetList(gui, registry);
				break;
			case SetupTab.Levels:
				DrawLevels(gui, setup);
				break;
			case SetupTab.Target:
				DrawMedal(gui, setup);
				break;
			case SetupTab.Clock:
				DrawClock(gui, setup);
				break;
			case SetupTab.Skips:
				DrawSkips(gui, setup);
				break;
			case SetupTab.Save:
				DrawSave(gui, registry);
				break;
			default:
				DrawPlayers(gui, setup);
				break;
		}
	}

	/// <summary>Over the tabs: whether settings out of reach show, and Undo and Redo at the right.</summary>
	private void DrawSetupTools(ImGui gui)
	{
		ConfigEntry<bool> shown = Plugin.Instance.MyConfig.ShowDisabledSettings;
		float gap = gui.Style.Layout.InnerSpacing;
		ImRect row = UiMetrics.ButtonRow(gui);
		ImRect toggle = row.TakeLeft(row.W * _toolsShare, gap, out ImRect buttons);
		ImRect undo = UiWidgets.Column(gui, buttons, 0, 2);
		ImRect redo = UiWidgets.Column(gui, buttons, 1, 2);

		shown.Value = UiFields.Toggle(gui, toggle, "Show Disabled Settings", shown.Value, shown.Description.Description);
		UiFields.Describe(
			gui,
			undo,
			"Undo",
			"Takes back the last change to your gamemode, a preset or a pasted code too. " + "Ctrl+Z does the same."
		);
		UiFields.Describe(gui, redo, "Redo", "Brings back what you undid last. Ctrl+Y does the same.");

		if (UiWidgets.ActionButton(gui, undo, UiIcon.Undo, "Undo", Color.Style.Action.Skip, _history.CanUndo))
		{
			_history.Undo();
		}

		if (UiWidgets.ActionButton(gui, redo, UiIcon.Redo, "Redo", Color.Style.Action.Skip, _history.CanRedo))
		{
			_history.Redo();
		}

		gui.AddSpacing(UiMetrics.Gap(gui) * 0.5f);
	}

	/// <summary>Opens Create Gamemode past its presets, for a gamemode picked already.</summary>
	private void EditRules(GamemodeRegistry registry)
	{
		_setupTab = SetupTab.Lobby;
		_setupPage.Forget();
		OpenSetup(registry);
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

	/// <summary>Keeps each change for Undo, a dragged slider or a typed number once it is let go. Ctrl+Z and Ctrl+Y work too.</summary>
	private void FollowChanges(ImGui gui)
	{
		if (Input.GetMouseButton(0) || UiFocus.Typing(gui))
		{
			return;
		}

		_history.Follow();

		if (!Input.GetKey(KeyCode.LeftControl) && !Input.GetKey(KeyCode.RightControl))
		{
			return;
		}

		if (Input.GetKeyDown(KeyCode.Z))
		{
			_history.Undo();
		}

		if (Input.GetKeyDown(KeyCode.Y))
		{
			_history.Redo();
		}
	}

	/// <summary>A gamemode was saved or deleted: its card and what was changed under it are of the old one.</summary>
	private void ForgetCard(string name)
	{
		_quickRules.Remove(SavedKey(name));
		_shown = null;
		_pinned = false;
	}

	private bool IsShown(string key)
	{
		return _shown != null && _shown.Key == key;
	}

	/// <summary>The kind picked last, else the one of the setup in use.</summary>
	private PlayKind Kind(GamemodeRegistry registry)
	{
		if (_kind != null)
		{
			return _kind.Value;
		}

		_kind = registry.Setup.HasOthers ? PlayKind.Multiplayer : PlayKind.Singleplayer;

		return _kind.Value;
	}

	/// <summary>From the setup back to the presets, once unsaved rules are dealt with.</summary>
	private void LeaveSetup()
	{
		if (AsksToSave(() => Customizing = false))
		{
			return;
		}

		Customizing = false;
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
			FrogNotification.Error($"{gamemode.Name} is no longer a rule code");
			return false;
		}

		registry.Use(rules);
		_saveName = gamemode.Name;
		FrogNotification.Success($"Rules in use: {gamemode.Name}");

		return true;
	}

	private bool LoadSaved(GamemodeRegistry registry, string key)
	{
		SavedGamemode saved =
			Plugin.Instance.Services.SavedGamemodes.All.FirstOrDefault(gamemode => SavedKey(gamemode.Name) == key);

		return saved != null && Load(registry, saved);
	}

	private int ModeCount(GamemodeRegistry registry)
	{
		GamemodeGroup group = registry.Groups.First(candidate => candidate.Id == Category(registry));

		return group.Variants.Count + group.ComingSoon.Count;
	}

	/// <summary>Opens Create Gamemode with the rules in use.</summary>
	private void OpenSetup(GamemodeRegistry registry)
	{
		Customizing = true;
		_history = new SetupHistory(registry);
	}

	private void PasteCode(GamemodeRegistry registry)
	{
		RunSettings rules = ReadClipboard(registry);

		if (rules == null)
		{
			Plugin.Instance.Services.Sounds.InvalidCode();
			FrogNotification.Error("Invalid code pasted: your clipboard holds no rule code");
			return;
		}

		UseRules(registry, rules);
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

	/// <summary>A preset's card, a multiplayer one's with the lobby picked last.</summary>
	private ModeDetail PresetDetail(ImGui gui, GamemodeRegistry registry, Gamemode preset)
	{
		RunSettings standard = registry.InLobby(preset, Plugin.Instance.MyConfig.HuntLobby.Value).CreateSettings();
		RunSettings rules = QuickRules(preset.Id, standard);

		rules.Lobby = standard.Lobby;

		ModeDetail detail = new(
			preset.Id,
			preset.DisplayName,
			preset.CardText,
			rules,
			GroupAccent(registry, registry.GroupOf(preset)),
			(square, colour) => DrawModeSymbol(gui, square, colour, preset)
		);

		detail.Standard = standard;
		detail.Picture = _officialPictureModes.Contains(preset.Id) ? Plugin.Instance.Services.Thumbnail.Texture : null;

		return detail;
	}

	/// <summary>The gamemode's rules as they were changed since the page opened, at first its <paramref name="standard" />.</summary>
	private RunSettings QuickRules(string key, RunSettings standard)
	{
		if (_quickRules.TryGetValue(key, out RunSettings known))
		{
			return known;
		}

		RunSettings rules = standard.Copy();

		_quickRules[key] = rules;

		return rules;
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

	/// <summary>The selected kind is where a step left out of the categories lands, and where B puts the focus back.</summary>
	private void RefocusKind(bool selected, ImRect column)
	{
		if (!selected)
		{
			return;
		}

		UiFocus.Entry(column);

		if (!_refocusKind)
		{
			return;
		}

		_refocusKind = false;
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

	/// <summary>Puts the focus on the row just drawn, when B left the buttons of its card.</summary>
	private void RefocusShown(string key)
	{
		if (!_refocusShown || !IsShown(key))
		{
			return;
		}

		_refocusShown = false;
		UiFocus.FocusLast();
	}

	/// <summary>The rows the page needs: as many as its longest column.</summary>
	private float RowCount(GamemodeRegistry registry)
	{
		if (Kind(registry) == PlayKind.Custom)
		{
			return Mathf.Max(_kinds.Length, 1f + _ruleRows + Plugin.Instance.Services.SavedGamemodes.All.Count);
		}

		return new[] { _kinds.Length, Categories(registry).Count, ModeCount(registry) }.Max();
	}

	/// <returns>True when it was saved. It needs a name.</returns>
	private bool SaveSetup(GamemodeRegistry registry, string typedName)
	{
		string name = typedName.Trim();

		if (name.Length == 0)
		{
			FrogNotification.Error("Give your gamemode a name first");
			return false;
		}

		_saveName = name;
		Plugin.Instance.Services.SavedGamemodes.Save(name, registry.CodeOf(registry.Setup));
		ForgetCard(name);
		FrogNotification.Success($"Saved as {name}");

		return true;
	}

	/// <summary>A saved setup's card. One whose code no longer reads says so, under the Broken symbol in red.</summary>
	private ModeDetail SavedDetail(ImGui gui, GamemodeRegistry registry, SavedGamemode gamemode)
	{
		RunSettings standard = registry.ParseCode(gamemode.Code);

		if (standard == null)
		{
			return new ModeDetail(
				SavedKey(gamemode.Name),
				gamemode.Name,
				$"Its code {gamemode.Code} is from an older version and no longer reads, so it cannot start. Delete it " +
				"under Create Gamemode and save the rules again.",
				null,
				Color.Style.Status.Bad,
				(square, colour) => UiIcons.Draw(gui, square, UiIcon.Warning, Color.Style.Status.Bad)
			);
		}

		RunSettings rules = QuickRules(SavedKey(gamemode.Name), standard);

		return new ModeDetail(
			SavedKey(gamemode.Name),
			gamemode.Name,
			"Your own gamemode.",
			rules,
			Color.Style.Action.Skip,
			SlidersSymbol(gui)
		) { Standard = standard };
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

	/// <summary>
	///     Shows a gamemode's card. Once one was <paramref name="chosen" /> by a click, pointing at another one on the way to
	///     the card changes nothing; the controller always shows the one in focus.
	/// </summary>
	private void ShowMode(string key, bool chosen, Func<ModeDetail> detail)
	{
		if (_pinned && !chosen && !UiFocus.Active)
		{
			return;
		}

		_pinned = chosen;
		Show(key, detail);
	}

	/// <summary>The card the detail card describes: the one shown last, else the picked category.</summary>
	private ModeDetail Shown(ImGui gui, GamemodeRegistry registry)
	{
		if (_shown != null)
		{
			return _shown;
		}

		if (_opensOn != null)
		{
			_shown = PresetDetail(gui, registry, _opensOn);

			return _shown;
		}

		PlayKind kind = Kind(registry);

		_shown = kind == PlayKind.Custom ? KindDetail(gui, registry, kind) : CategoryDetail(gui, registry, Category(registry));

		return _shown;
	}

	/// <summary>Starts the shown gamemode, or opens all of its rules.</summary>
	/// <returns>True when the hunt can start right away.</returns>
	private bool StartOrEdit(GamemodeRegistry registry, bool starts, bool edits)
	{
		if ((!starts && !edits) || !Take(registry, _shown))
		{
			return false;
		}

		if (!edits)
		{
			return Play(registry.Setup);
		}

		EditRules(registry);

		return false;
	}

	/// <summary>Puts the shown gamemode into the setup, with the rules changed under its card.</summary>
	/// <returns>True when its rules are in use.</returns>
	private bool Take(GamemodeRegistry registry, ModeDetail shown)
	{
		Gamemode preset = registry.All.FirstOrDefault(mode => mode.Id == shown.Key);

		if (preset != null)
		{
			registry.Pick(registry.InLobby(preset, shown.Settings.Lobby));
			_saveName = "";
		}

		if (preset == null && !LoadSaved(registry, shown.Key))
		{
			return false;
		}

		if (!registry.Setup.SameRules(shown.Settings))
		{
			registry.Use(shown.Settings.Copy());
		}

		return true;
	}

	/// <summary>Whether the setup has rules no preset and no saved gamemode has. Left unsaved once, it is not asked about again.</summary>
	private bool Unsaved(GamemodeRegistry registry)
	{
		string code = registry.CodeOf(registry.Setup);

		return registry.Recognize(registry.Setup) == null && code != _unsavedCode &&
		       Plugin.Instance.Services.SavedGamemodes.All.All(gamemode => gamemode.Code != code);
	}

	private void UseCode(GamemodeRegistry registry)
	{
		RunSettings rules = registry.ParseCode(_typedCode);

		if (rules == null)
		{
			_codeError = $"'{_typedCode}' is no rule code. A code is a preset's name, like AuthorTimeHuntClassic, or " +
			             "five words, with typed numbers at the end, like -T47.";
			FrogNotification.Error("That is no rule code");
			return;
		}

		UseRules(registry, rules);
	}

	/// <summary>Puts the rules of a typed or pasted code into the setup, and their code into the field.</summary>
	private void UseRules(GamemodeRegistry registry, RunSettings rules)
	{
		registry.Use(rules);
		_typedCode = registry.CodeOf(registry.Setup);
		_shownCode = _typedCode;
		_codeError = null;
		FrogNotification.Success($"Rules in use: {registry.Current().DisplayName}");
	}
}
