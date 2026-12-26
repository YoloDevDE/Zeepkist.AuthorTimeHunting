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
	/// <summary>How tall a row of the category and mode columns is, in rows.</summary>
	private const float _menuRowRows = 1.6f;

	/// <summary>
	///     How much of the page's width the kinds take, the categories beside them and the modes beside those. The card
	///     has the rest.
	/// </summary>
	private const float _kindShare = 0.19f;

	private const float _categoryShare = 0.21f;

	private const float _modeShare = 0.23f;

	private const string _singleplayerDescription =
		"A hunt of your own, in a private lobby: the Author Time Hunt, the other medals, special pools of levels and "
		+ "your playlists.";

	private const string _adjustUiDescription =
		"Set up the HUD while you drive: where the Run Bar and the Level Card sit, how big they and the Stopwatch "
		+ "are, and how big their text is. A made-up hunt shows every change. Outside a lobby it opens a private one "
		+ "of its own, and Done takes you back to the main menu.";

	private const string _customizeDescription =
		"Build a gamemode of your own, rule by rule, or start one you saved before.";

	private const string _customKey = "custom";

	private const string _savedKey = "saved";

	private const string _customDescription =
		"Set every rule yourself: players, levels, medals, the clock and when the hunt ends. Then save it, or share it "
		+ "as a code.";

	/// <summary>How tall Start Hunt is, in button heights. Tall enough for its word and why it is gray.</summary>
	private const float _startRows = 2.4f;

	private const int _clockStartMs = 3600000;

	private const int _clockPenaltyMs = 300000;

	/// <summary>The medals or levels a hunt ends after, once they are switched on.</summary>
	private const int _endCountStart = 10;

	/// <summary>The rerolls a hunt gets once they are switched on.</summary>
	private const int _rerollStart = 3;

	/// <summary>How often Paste Code reads the clipboard again to see whether it holds a rule code.</summary>
	private const float _clipboardCheckSeconds = 0.5f;

	/// <summary>The longest clipboard that is read as a code at all. A code of seven words is far shorter.</summary>
	private const int _longestCode = 120;

	private const string _endDescription =
		"Never: the hunt runs until you end it, or its playlist is through. Or any of Medals, Levels and Time: the hunt "
		+ "ends with whichever comes first.";

	/// <summary>The level pools step 4 offers, in the order of their cards.</summary>
	private static readonly LevelPool[] _pools =
		[LevelPool.Any, LevelPool.UnbeatenAuthor, LevelPool.NoRecords, LevelPool.WithMedals];

	/// <summary>What a playlist does once it is through, in the order of their cards.</summary>
	private static readonly PlaylistEnd[] _playlistEnds = [PlaylistEnd.EndHunt, PlaylistEnd.StartOver, PlaylistEnd.Missed];

	private static readonly FinishPause[] _finishPauses =
		[FinishPause.FinishLine, FinishPause.AllCheckpoints, FinishPause.Never];

	/// <summary>The two answers of a yes or no row, yes first.</summary>
	private static readonly bool[] _yesNo = [true, false];

	/// <summary>Whether the hunt is for the whole lobby: Singleplayer first, then Multiplayer.</summary>
	private static readonly bool[] _players = [false, true];

	private static readonly LobbyKind[] _lobbyKinds = [LobbyKind.Public, LobbyKind.Private];

	private static readonly MultiplayerMode[] _multiplayerModes = [MultiplayerMode.LobbyHunt, MultiplayerMode.Free4All];

	private static readonly PointTable[] _pointTables = [PointTable.Fixed, PointTable.ByCount];

	/// <summary>The modes whose card shows the mod's official picture: the hunt as the picture shows it.</summary>
	private static readonly string[] _officialPictureModes = ["normal", "classic"];

	private static readonly HuntEnd[] _huntEnds = [HuntEnd.Never, HuntEnd.Medals, HuntEnd.Levels, HuntEnd.Time];

	private static readonly SetupTab[] _setupTabs = [SetupTab.Players, SetupTab.Levels, SetupTab.Gameplay];

	private static readonly PlayKind[] _kinds =
		[PlayKind.AdjustUi, PlayKind.Singleplayer, PlayKind.Multiplayer, PlayKind.Customize];

	private static readonly LevelAdvance[] _advances =
		[LevelAdvance.SnipeWindow, LevelAdvance.FixedTimer, LevelAdvance.Quota, LevelAdvance.Manual];

	/// <summary>The rerolls a hunt can get, without the 0 that means they are switched off.</summary>
	private static readonly int[] _rerollCounts = RuleCode.RerollCounts.Where(count => count > 0).ToArray();

	/// <summary>The counts that can end a hunt, without the 0 that means it is switched off.</summary>
	private static readonly int[] _endCounts = RuleCode.EndCounts.Where(count => count > 0).ToArray();

	/// <summary>The cards side by side across the whole page.</summary>
	private readonly int _modeColumns;

	private readonly PlaylistPicker _playlists = new();

	/// <summary>The setup on the left, what the pointed row does on the right.</summary>
	private readonly UiDescribedPage _setupPage = new();

	private readonly UiTabs _setupTabBar = new();

	/// <summary>The saved playlist last put into the setup, so it is copied in once, not every frame.</summary>
	private PlaylistSaveJSON _appliedPlaylist;

	/// <summary>The category whose modes the third column lists: a group's id, saved or custom. Null until drawn.</summary>
	private string _category;

	/// <summary>Where the category column sat last frame, so B knows the focus was on a category.</summary>
	private ImRect _categoryColumn;

	/// <summary>When the clipboard was last read for <see cref="_clipboardCode" />.</summary>
	private float _clipboardCheckedAt = float.MinValue;

	/// <summary>The rule code on the clipboard when it was last read, or null when it held none.</summary>
	private string _clipboardCode;

	/// <summary>Why the code typed last was not used, or null.</summary>
	private string _codeError;

	/// <summary>The kind whose categories the second column lists. Null until drawn.</summary>
	private PlayKind? _kind;

	/// <summary>Where the mode column sat last frame, so B knows the focus was on a mode.</summary>
	private ImRect _modeColumn;

	/// <summary>Whether the setup lists every preset under the one it starts from.</summary>
	private bool _presetListOpen;

	/// <summary>B left the modes, or A pressed a kind: the next frame puts the focus on the selected category.</summary>
	private bool _refocusCategory;

	/// <summary>B left the categories: the next frame puts the focus back on the selected kind.</summary>
	private bool _refocusKind;

	/// <summary>A on a category: the next frame puts the focus on its first mode.</summary>
	private bool _refocusMode;

	/// <summary>The name the setup is saved under: what the player typed, or the saved setup loaded last.</summary>
	private string _saveName = "";

	/// <summary>The tab of the setup that is open.</summary>
	private SetupTab _setupTab = SetupTab.Players;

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

		if (!Customizing)
		{
			DrawUnfinishedRun(gui);

			return DrawPresets(gui, registry);
		}

		Gamemode mode = registry.Current();

		return _setupPage.Draw(gui, () => DrawSetup(gui, registry), mode.DisplayName, mode.Description);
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
		_setupTab = SetupTab.Players;
		_startAfterPick = false;
		_shown = null;
		_category = null;
		_kind = null;
		_refocusCategory = false;
		_refocusKind = false;
		_refocusMode = false;
	}

	/// <summary>
	///     B with the focus on a mode or a category: the focus goes back one column. False when the focus was
	///     elsewhere.
	/// </summary>
	public bool StepBack()
	{
		if (CanGoBack)
		{
			return false;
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

	/// <summary>
	///     Why no hunt can start right now, whatever its playlist, or null. A run left behind only holds back a hunt of
	///     your own. Without Steam or Zeepkist's server there is no Zeepkist Online to hunt in, and without GTR no
	///     levels picked by their records. Both servers only count as down once every retry failed.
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

		if (Down(services.Health.Steam))
		{
			return "Steam is offline. A hunt needs Zeepkist Online, and that needs Steam.";
		}

		if (Down(services.Health.Zeepkist))
		{
			return "Zeepkist's server does not answer. Try again in a few minutes.";
		}

		if (setup.Pool != LevelPool.Any && Down(services.Health.GraphQl))
		{
			return "GTR is down. This hunt picks its levels by their records, which only GTR has.";
		}

		return null;
	}

	/// <summary>Asked and found down. Not asked yet does not hold a hunt back.</summary>
	private static bool Down(HealthStatus status)
	{
		return status.Checked && !status.IsUp;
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

		ImRect trash = UiWidgets.Column(gui, row, 2, 3);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 0, 3), UiIcon.Play, "Resume",
			    Color.Style.Action.Resume))
		{
			AthRequests.Resume();
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, row, 1, 3), UiIcon.Stop, "Stop", Color.Style.Action.Stop))
		{
			RunArchive.SaveAbandoned(services);
		}

		if (UiHold.Button(gui, trash, "Hold Trash to throw the run away: no History, no trophies, no stats",
			    () => UiWidgets.IconButton(gui, trash, UiIcon.Trash, "Trash", Color.Style.Action.Stop)))
		{
			RunArchive.Trash(services);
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
		float gap = UiMetrics.Gap(gui) * 2f;
		float row = gui.GetRowHeight() * _menuRowRows;
		ImRect area = gui.AddLayoutRect(gui.GetLayoutWidth(), Mathf.Max(gui.GetLayoutHeight(), row * RowCount(registry)));
		ImRect kindColumn = new(area.X, area.Y, area.W * _kindShare, area.H);
		ImRect categoryColumn = new(kindColumn.Right + gap, area.Y, area.W * _categoryShare, area.H);
		ImRect modeColumn = new(categoryColumn.Right + gap, area.Y, area.W * _modeShare, area.H);
		ImRect island = new(modeColumn.Right + gap, area.Y, area.Right - modeColumn.Right - gap, area.H);

		DrawKinds(gui, registry, kindColumn, row);
		DrawCategories(gui, registry, categoryColumn, row, Categories(registry));

		bool start = DrawModes(gui, registry, new UiColumn(modeColumn, row));
		ModeDetail shown = Shown(gui, registry);

		_categoryColumn = categoryColumn;
		_modeColumn = modeColumn;
		ModeDetailCard.Draw(gui, island, shown, shown.Settings == null ? null : RunBlocker(shown.Settings));

		return start;
	}

	/// <summary>The rows the page needs: as many as its longest column, the kinds or the categories.</summary>
	private int RowCount(GamemodeRegistry registry)
	{
		return Mathf.Max(_kinds.Length, Categories(registry).Count);
	}

	/// <summary>
	///     The categories of the picked kind: the groups of hunts of your own, the multiplayer group, or the player's
	///     saved setups while there are any and the way into the setup.
	/// </summary>
	private List<(string Key, string Label, Color32 Accent)> Categories(GamemodeRegistry registry)
	{
		PlayKind kind = Kind(registry);

		if (kind == PlayKind.AdjustUi)
		{
			return [];
		}

		if (kind != PlayKind.Customize)
		{
			return registry.Groups.Where(group => group.Multiplayer == (kind == PlayKind.Multiplayer))
				.Select(group => (group.Id, group.Name, GroupAccent(registry, group))).ToList();
		}

		List<(string Key, string Label, Color32 Accent)> categories = [];

		if (Plugin.Instance.Services.SavedGamemodes.All.Count > 0)
		{
			categories.Add((_savedKey, "Your Gamemodes", Color.Style.Action.Skip));
		}

		categories.Add((_customKey, "Create Your Own", Color.Style.Action.Skip));

		return categories;
	}

	/// <summary>The kind picked last, else the one of the setup in use.</summary>
	private PlayKind Kind(GamemodeRegistry registry)
	{
		if (_kind != null)
		{
			return _kind.Value;
		}

		_kind = registry.Setup.Multiplayer ? PlayKind.Multiplayer : PlayKind.Singleplayer;

		return _kind.Value;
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

	private void DrawKinds(ImGui gui, GamemodeRegistry registry, ImRect column, float row)
	{
		UiColumn rows = new(column, row);

		foreach (PlayKind kind in _kinds)
		{
			DrawKind(gui, registry, column, rows.Row(1f), kind);
		}
	}

	/// <summary>
	///     A kind. Under the pointer or the focus its categories show; A or right moves on to its selected one. B on
	///     a category comes back here. Adjust UI has no categories: the card describes it, and a press opens it.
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

		if (kind == PlayKind.AdjustUi)
		{
			PointAdjustUi(gui, state);
			return;
		}

		ChooseKind(gui, registry, kind);

		if (state != CardState.Pressed)
		{
			return;
		}

		_refocusCategory = true;
	}

	/// <summary>Adjust UI becomes the picked kind, so the kind picked before lets go and its categories go away.</summary>
	private void PointAdjustUi(ImGui gui, CardState state)
	{
		_kind = PlayKind.AdjustUi;
		_category = null;
		Show(KindKey(PlayKind.AdjustUi), () => AdjustUiDetail(gui));

		if (state != CardState.Pressed)
		{
			return;
		}

		AthRequests.AdjustUi();
	}

	private static ModeDetail AdjustUiDetail(ImGui gui)
	{
		return new ModeDetail(KindKey(PlayKind.AdjustUi), KindName(PlayKind.AdjustUi), _adjustUiDescription, null,
			KindAccent(PlayKind.AdjustUi), (square, colour) => UiIcons.Draw(gui, square, UiIcon.Sliders, colour));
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

	/// <summary>Picks a kind: its categories show, the one fitting the setup selected, and the card describes it.</summary>
	private void ChooseKind(ImGui gui, GamemodeRegistry registry, PlayKind kind)
	{
		if (_kind != kind)
		{
			_kind = kind;
			_category = null;
		}

		Show(KindKey(kind), () => KindDetail(gui, registry, kind));
	}

	private static string KindKey(PlayKind kind)
	{
		return $"kind:{kind}";
	}

	private static string KindName(PlayKind kind)
	{
		return kind switch
		{
			PlayKind.AdjustUi => "Adjust UI",
			PlayKind.Multiplayer => "Multiplayer",
			PlayKind.Customize => "Customize Gamemode",
			_ => "Singleplayer"
		};
	}

	/// <summary>
	///     Singleplayer wears the author purple of the hunt the mod is named for, Adjust UI the green of a go, the
	///     others the page's accent.
	/// </summary>
	private static Color32 KindAccent(PlayKind kind)
	{
		return kind switch
		{
			PlayKind.Singleplayer => Color.Zeepkist.Medal.Author,
			PlayKind.AdjustUi => Color.Style.Action.Resume,
			_ => Color.Style.Action.Skip
		};
	}

	/// <summary>What the kinds' card says, with the mod's picture for the hunts of your own.</summary>
	private static ModeDetail KindDetail(ImGui gui, GamemodeRegistry registry, PlayKind kind)
	{
		switch (kind)
		{
			case PlayKind.Multiplayer:
				GamemodeGroup multiplayer = registry.Groups.First(group => group.Multiplayer);

				return new ModeDetail(KindKey(kind), KindName(kind), multiplayer.Description, null, KindAccent(kind),
					(square, colour) => UiIcons.Draw(gui, square, UiIcon.People, colour));
			case PlayKind.Customize:
				return new ModeDetail(KindKey(kind), KindName(kind), _customizeDescription, null, KindAccent(kind),
					SlidersSymbol(gui));
			default:
				ModeDetail detail = new(KindKey(kind), KindName(kind), _singleplayerDescription, null, KindAccent(kind),
					(square, colour) => DrawModeSymbol(gui, square, colour, registry.Groups[0].Variants[0]));

				detail.Picture = Plugin.Instance.Services.Thumbnail.Texture;

				return detail;
		}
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
		if (Kind(registry) == PlayKind.AdjustUi)
		{
			return false;
		}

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

	/// <summary>The card the detail card describes: the one shown last, else the picked category.</summary>
	private ModeDetail Shown(ImGui gui, GamemodeRegistry registry)
	{
		if (_shown != null)
		{
			return _shown;
		}

		if (Kind(registry) == PlayKind.AdjustUi)
		{
			_shown = AdjustUiDetail(gui);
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

	private static string AdvanceName(LevelAdvance advance)
	{
		return advance switch
		{
			LevelAdvance.SnipeWindow => "Snipe",
			LevelAdvance.FixedTimer => "Timer",
			LevelAdvance.Quota => "Quota",
			_ => "Manual"
		};
	}

	/// <summary>When the lobby moves on to the next level. Manual leaves it to the skips.</summary>
	private static string AdvanceNote(LevelAdvance advance)
	{
		return advance switch
		{
			LevelAdvance.SnipeWindow => "Snipe: the first medal on a level starts a countdown. When it runs out, the "
			                            + "lobby moves on.",
			LevelAdvance.FixedTimer => "Timer: every level runs as long, medal or not. Then the lobby moves on.",
			LevelAdvance.Quota => "Quota: the lobby moves on once enough of it has the medal.",
			_ => "Manual: the lobby only moves on when the host skips."
		};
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

	/// <summary>A mode still to come: grayed out, and a press does nothing.</summary>
	private static void DrawComingSoonRow(ImGui gui, ImRect rect, string label)
	{
		UiFields.BeginDisabled(gui, true);
		UiWidgets.MenuRow(gui, rect, label, Color.Style.Action.Restart, false, false);
		UiFields.EndDisabled(gui);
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

		DrawBrokenMark(gui, rect, registry, gamemode);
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

		UiIcons.Draw(gui, new ImRect(rect.Right - size * 1.4f, rect.Center.y - size * 0.5f, size, size), UiIcon.Warning,
			Color.Style.Status.Bad);
	}

	private static string SavedKey(SavedGamemode gamemode)
	{
		return $"{_savedKey}:{gamemode.Name}";
	}

	/// <summary>A saved setup's card. One whose code no longer reads says so, under the Broken symbol in red.</summary>
	private static ModeDetail SavedDetail(ImGui gui, GamemodeRegistry registry, SavedGamemode gamemode)
	{
		RunSettings rules = registry.ParseCode(gamemode.Code);

		if (rules == null)
		{
			return new ModeDetail(SavedKey(gamemode), gamemode.Name,
				$"Its code {gamemode.Code} is from an older version and no longer reads, so it cannot start. Delete it "
				+ "under Customize Gamemode and save the rules again.", null, Color.Style.Status.Bad,
				(square, colour) => UiIcons.Draw(gui, square, UiIcon.Warning, Color.Style.Status.Bad));
		}

		return new ModeDetail(SavedKey(gamemode), gamemode.Name, $"Your own gamemode. Its code: {gamemode.Code}",
			rules, Color.Style.Action.Skip, SlidersSymbol(gui));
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
	///     The setup: the rules in a folder with a tab for each step, Start Hunt under it, and under that, on every
	///     tab, the preset it starts from with its code and the saved setups. Any change makes it custom, unless it
	///     lands on the rules of another preset. Multiplayer plays by the same steps.
	/// </summary>
	/// <returns>True when Start Hunt was pressed and the hunt can start.</returns>
	private bool DrawSetup(ImGui gui, GamemodeRegistry registry)
	{
		DrawBackToPresets(gui);
		DrawUnfinishedRun(gui);

		RunSettings setup = registry.Setup;

		_setupTab = _setupTabBar.Begin(gui, _setupTabs, _setupTab, tab => tab.ToString());
		DrawSetupTab(gui, setup);
		_setupTabBar.End(gui);

		bool start = DrawStart(gui, setup);

		DrawGamemode(gui, registry);

		return start;
	}

	private void DrawSetupTab(ImGui gui, RunSettings setup)
	{
		switch (_setupTab)
		{
			case SetupTab.Levels:
				DrawLevels(gui, setup);
				break;
			case SetupTab.Gameplay:
				DrawGameplay(gui, setup);
				break;
			default:
				DrawPlayers(gui, setup);
				break;
		}
	}

	/// <summary>The preset the setup starts from, its name and code, and the setups saved before.</summary>
	private void DrawGamemode(ImGui gui, GamemodeRegistry registry)
	{
		Section(gui, "GAMEMODE");
		DrawPresetList(gui, registry);
		DrawCode(gui, registry);
		DrawCodeInput(gui, registry);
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
		UiFields.Describe(gui, row, "Save as", "Saves the setup under this name in Your Gamemodes, to start it again "
		                                       + "from the gamemodes or share its code. A gamemode below loads its "
		                                       + "rules back into the setup.");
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

		bool broken = registry.ParseCode(gamemode.Code) == null;

		if (UiWidgets.IconButton(gui, load, broken ? UiIcon.Warning : UiIcon.Sliders, $"{gamemode.Name} - {gamemode.Code}",
			    broken ? Color.Style.Status.Bad : Color.Style.Action.Skip))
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
		UiFields.Describe(gui, row, "Preset", "The preset the setup starts from. Press it to pick another. Any change "
		                                      + "after that makes the setup a gamemode of your own.");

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
		ImRect field = row.TakeLeft(row.W - row.H - gui.Style.Layout.InnerSpacing, gui.Style.Layout.InnerSpacing,
			out ImRect mark);
		ImRect buttons = UiMetrics.ButtonRow(gui);

		UiFields.Describe(gui, row, "Rule Code", "Every setup has a code of five words, a multiplayer hunt one or two "
		                                         + "more. Copy it to share your rules, or type or paste somebody "
		                                         + "else's and use it.");
		gui.TextEdit(ref _typedCode, field, false);
		DrawCodeMark(gui, mark, code);

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, buttons, 0, 3), UiIcon.Sliders, "Use Code",
			    Color.Style.Action.Resume))
		{
			UseCode(registry);
		}

		if (UiWidgets.IconButton(gui, UiWidgets.Column(gui, buttons, 1, 3), UiIcon.Playlist, "Copy Code",
			    Color.Style.Action.Skip))
		{
			GUIUtility.systemCopyBuffer = code;
			FrogNotification.Success($"Rule code {code} copied");
		}

		DrawPaste(gui, registry, UiWidgets.Column(gui, buttons, 2, 3));
		DrawCompletions(gui, registry);
		DrawCodeError(gui);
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

	private static string PasteNote(string copied)
	{
		if (copied == null)
		{
			return "Your clipboard holds no rule code. Copy one first, from a friend or from a shared gamemode.";
		}

		return $"Uses the rule code on your clipboard: {copied}.";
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

	/// <summary>
	///     Players: a hunt of your own, or the Community Medal Hunt. The lobby's rules stand under it, grayed out for a
	///     hunt of your own.
	/// </summary>
	private void DrawPlayers(ImGui gui, RunSettings setup)
	{
		setup.Multiplayer = UiFields.Choice(gui, "Players", setup.Multiplayer, _players,
			multiplayer => multiplayer ? "Multiplayer" : "Singleplayer",
			"Singleplayer: a hunt of your own, in a private lobby. Multiplayer: it runs in the lobby you host, or "
			+ "opens one of its own. Only you need the mod: everyone else follows it on the server message, the "
			+ "leaderboard and the chat.");
		DrawCommunityStop(gui);
		DrawRows(gui, setup.Multiplayer, setup, MultiplayerPreview, settings => DrawMultiplayer(gui, settings));
	}

	/// <summary>The mode, its points, the lobby and when the lobby moves on, with what each way of moving on needs.</summary>
	private static void DrawMultiplayer(ImGui gui, RunSettings settings)
	{
		gui.BeginIndent();
		settings.Mode = UiFields.Choice(gui, "Mode", settings.Mode, _multiplayerModes, ModeName, ModeNote(settings.Mode));
		DrawRows(gui, settings.Mode == MultiplayerMode.Free4All, settings, Copy,
			shown => shown.Points = UiFields.Choice(gui, "Points", shown.Points, _pointTables, PointTableName,
				$"Only for a Free4All. {PointTableNote(shown.Points)}"));
		settings.Lobby = UiFields.Choice(gui, "Lobby", settings.Lobby, _lobbyKinds, kind => kind.ToString(),
			LobbyNote(settings.Lobby));
		UiFields.Text(gui, "Lobby Name", Plugin.Instance.MyConfig.LobbyName);
		settings.Advance = UiFields.Choice(gui, "Next Level", settings.Advance, _advances, AdvanceName,
			AdvanceNote(settings.Advance));
		DrawAdvance(gui, settings, LevelAdvance.SnipeWindow, shown => DrawSnipe(gui, shown));
		DrawAdvance(gui, settings, LevelAdvance.FixedTimer, shown => DrawLevelTime(gui, shown));
		DrawAdvance(gui, settings, LevelAdvance.Quota, shown => DrawQuota(gui, shown));
		gui.EndIndent();
	}

	/// <summary>What a way of moving on needs, grayed out with the defaults while another way is chosen.</summary>
	private static void DrawAdvance(ImGui gui, RunSettings settings, LevelAdvance advance, Action<RunSettings> rows)
	{
		DrawRows(gui, settings.Advance == advance, settings, _ => new RunSettings(), rows);
	}

	private static void DrawSnipe(ImGui gui, RunSettings settings)
	{
		settings.SnipeSeconds = UiFields.Steps(gui, "Snipe Window", settings.SnipeSeconds, RuleCode.SnipeSeconds,
			seconds => seconds == 0 ? "First medal" : SecondsName(seconds),
			"For Next Level: Snipe. How long the rest of the lobby has after the first medal on a level. At First "
			+ "medal, the first medal ends the level.");
	}

	private static void DrawLevelTime(ImGui gui, RunSettings settings)
	{
		settings.LevelMinutes = UiFields.Steps(gui, "Level Time", settings.LevelMinutes, RuleCode.LevelMinutes,
			MinutesName, "For Next Level: Timer. How long every level runs, medal or not.");
	}

	/// <summary>The quota as a number of players or as a share of the lobby - one of the two - and its time cap.</summary>
	private static void DrawQuota(ImGui gui, RunSettings settings)
	{
		bool players = UiFields.Choice(gui, "Quota Counts", settings.QuotaPlayers > 0, _yesNo,
			counted => counted ? "Players" : "Share",
			"For Next Level: Quota. Players: a number of players needs the medal. Share: a share of the lobby does.");

		DrawRows(gui, !players, settings, Copy,
			shown => shown.QuotaPercent = UiFields.Steps(gui, "Quota Share", shown.QuotaPercent,
				RuleCode.QuotaPercents, percent => $"{percent}%",
				"The share of the lobby that needs the medal before the lobby moves on."));
		DrawRows(gui, players, settings, Copy,
			shown => shown.QuotaPlayers = UiFields.Steps(gui, "Quota Players", Math.Max(shown.QuotaPlayers, 1),
				RuleCode.QuotaPlayers, count => count.ToString(),
				"How many players need the medal before the lobby moves on."));
		settings.QuotaPlayers = players ? Math.Max(settings.QuotaPlayers, 1) : 0;
		settings.LevelMinutes = UiFields.Steps(gui, "Level Time Cap", settings.LevelMinutes, RuleCode.QuotaMinutes,
			minutes => minutes == 0 ? "No cap" : MinutesName(minutes),
			"The longest a level runs while the quota is not met. No cap waits for the quota.");
	}

	/// <summary>Levels: random ones from a pool, or a playlist in its order. The rows of the other one are grayed out.</summary>
	private void DrawLevels(ImGui gui, RunSettings setup)
	{
		setup.RandomPlaylist = UiFields.Choice(gui, "Levels", setup.RandomPlaylist, _yesNo,
			random => random ? "Random" : "Playlist",
			"Random: workshop levels drawn from a pool. Playlist: one of your saved playlists.");
		DrawRows(gui, setup.RandomPlaylist, setup, Copy, settings => DrawRandomLevels(gui, settings));
		DrawRows(gui, !setup.RandomPlaylist, setup, Copy, settings => DrawPlaylistLevels(gui, settings));
	}

	private static void DrawRandomLevels(ImGui gui, RunSettings settings)
	{
		settings.Pool = UiFields.Choice(gui, "Pool", settings.Pool, _pools, PoolName,
			$"For Random levels. {GamemodeRules.Levels(settings)}");
		settings.RejectDuplicateLevels = !UiFields.Choice(gui, "Repeats", !settings.RejectDuplicateLevels, _yesNo,
			allowed => allowed ? "Allowed" : "Never",
			"For Random levels. Allowed: a level may come up again in the same run. Never: every level of a run is "
			+ "a new one.");
		DrawRows(gui, !settings.Multiplayer, settings, Copy, shown => DrawRerolls(gui, shown));
	}

	/// <summary>Whether the Start Window may draw another first level, and how often.</summary>
	private static void DrawRerolls(ImGui gui, RunSettings settings)
	{
		bool on = UiFields.Choice(gui, "Rerolls", settings.Rerolls > 0, _yesNo, OnOffName,
			"For Random levels in Singleplayer. On: the Start Window lets you draw another first level. Off: the first "
			+ "level drawn is the one you play.");

		if (!on)
		{
			settings.Rerolls = 0;
		}

		if (on && settings.Rerolls == 0)
		{
			settings.Rerolls = _rerollStart;
		}

		DrawRows(gui, on, settings, RerollPreview,
			shown => shown.Rerolls = UiFields.Steps(gui, "Reroll Count", shown.Rerolls, _rerollCounts,
				count => count.ToString(), "For Rerolls. How often the Start Window may draw another first level."));
	}

	/// <summary>The playlist, its order and what it does once it is through. Grayed out, no playlist is put in.</summary>
	private void DrawPlaylistLevels(ImGui gui, RunSettings settings)
	{
		if (!UiFields.Disabled)
		{
			ApplyPlaylist(settings);
		}

		DrawPlaylistButton(gui, _appliedPlaylist);
		DrawOrder(gui, settings);
		settings.PlaylistEnd = UiFields.Choice(gui, "Playlist End", settings.PlaylistEnd, _playlistEnds,
			PlaylistEndName, $"For a Playlist. {GamemodeRules.PlaylistThrough(PlaylistPreview(settings))}");
	}

	/// <summary>
	///     Gameplay: the medal that takes a level, whether a tie with it is enough and the free skips, then what ends
	///     the hunt.
	/// </summary>
	private static void DrawGameplay(ImGui gui, RunSettings setup)
	{
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "MEDALS");
		setup.Goal = UiFields.Choice(gui, "Medal", setup.Goal, RunSettings.Ladder, MedalChoiceName, MedalPicture,
			GamemodeRules.Goal(setup));
		setup.TiesCount = UiFields.Choice(gui, "Ties", setup.TiesCount, _yesNo,
			count => count ? "Count" : "Don't count",
			"Count: a time equal to the target takes it too. Don't count: only a faster time does.");
		DrawRows(gui, setup.Timed, setup, ClockPreview, settings => DrawFreeSkips(gui, settings));
		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "CLOCK");
		DrawClockStops(gui, setup);
		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, 0.85f), "END");
		DrawEnd(gui, setup);
	}

	/// <summary>
	///     Which finish stops the clock until the next attempt - in Singleplayer, a lobby's clock never stops for one
	///     player - and whether ATH Pause may stop it.
	/// </summary>
	private static void DrawClockStops(ImGui gui, RunSettings setup)
	{
		DrawRows(gui, !setup.Multiplayer, setup, Copy,
			settings => settings.FinishPause = UiFields.Choice(gui, "Pause at Finish", settings.FinishPause,
				_finishPauses, FinishPauseName,
				"Singleplayer. Finish Line: crossing the finish stops the clock until you respawn, even with a "
				+ "checkpoint missed. All Checkpoints: only a finish with every checkpoint does. Never: the clock runs "
				+ "on until ATH Pause."));
		setup.PauseAllowed = UiFields.Choice(gui, "ATH Pause", setup.PauseAllowed, _yesNo,
			allowed => allowed ? "Allowed" : "Never",
			"Allowed: ATH Pause in the pause menu stops the clock for a break. Never: no break, the clock always runs.");
	}

	/// <summary>The medal under the target that skips for free, and the free skips the hunt starts with.</summary>
	private static void DrawFreeSkips(ImGui gui, RunSettings settings)
	{
		int goal = RunSettings.LadderIndex(settings.Goal);
		List<int> steps = Enumerable.Range(0, RunSettings.Ladder.Length - goal).ToList();
		string skips = SkipsNote(settings);

		settings.SkipStep = UiFields.Choice(gui, "Free Skip Medal", RunSettings.LadderIndex(settings.SkipMedal) - goal,
			steps, step => step == 0 ? "None" : MedalChoiceName(RunSettings.Ladder[goal + step]),
			step => step == 0 ? null : MedalPicture(RunSettings.Ladder[goal + step]),
			$"The medal under the target that still lets you skip for free. {skips}");
		settings.FreeSkips = UiFields.Steps(gui, "Free Skips", settings.FreeSkips, RuleCode.FreeSkipCounts,
			count => count.ToString(), $"The skips the hunt starts with that cost no time. {skips}");
	}

	/// <summary>What the skips cost under these rules. Grayed out, why there are no free skips.</summary>
	private static string SkipsNote(RunSettings settings)
	{
		if (UiFields.Disabled)
		{
			return "Without a time limit every skip is free. Pick Time under End to give a skip a cost.";
		}

		return string.Join(" ", GamemodeRules.Skips(settings));
	}

	/// <summary>
	///     What ends the hunt: Never, or any of a count of medals, a count of levels and the time limit, the first one
	///     reached. Each one's rows stand under it, grayed out while it is off.
	/// </summary>
	private static void DrawEnd(ImGui gui, RunSettings setup)
	{
		PressEnd(setup, UiFields.Toggles(gui, "Ends After", _huntEnds, end => Ends(setup, end), end => end.ToString(),
			_endDescription));
		gui.BeginIndent();
		DrawRows(gui, setup.EndTargets > 0, setup, EndPreview,
			settings => settings.EndTargets = UiFields.Steps(gui, "Medals", settings.EndTargets, _endCounts,
				count => count.ToString(), "For Ends After: Medals. The hunt ends once this many medals are taken."));
		DrawRows(gui, setup.EndLevels > 0, setup, EndPreview,
			settings => settings.EndLevels = UiFields.Steps(gui, "Levels", settings.EndLevels, _endCounts,
				count => count.ToString(), "For Ends After: Levels. The hunt ends after this many levels, taken or "
				                           + "skipped."));
		DrawRows(gui, setup.Timed, setup, ClockPreview, settings => DrawTimeLimit(gui, settings));
		gui.EndIndent();
	}

	/// <summary>Whether the end is switched on. Never is, while nothing else is.</summary>
	private static bool Ends(RunSettings setup, HuntEnd end)
	{
		return end switch
		{
			HuntEnd.Medals => setup.EndTargets > 0,
			HuntEnd.Levels => setup.EndLevels > 0,
			HuntEnd.Time => setup.Timed,
			_ => setup.EndTargets == 0 && setup.EndLevels == 0 && !setup.Timed
		};
	}

	/// <summary>A pressed end switches on or off. Never switches every other one off.</summary>
	private static void PressEnd(RunSettings setup, int pressed)
	{
		if (pressed < 0)
		{
			return;
		}

		switch (_huntEnds[pressed])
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

	/// <summary>The time limit, what a skip costs and what a medal puts back.</summary>
	private static void DrawTimeLimit(ImGui gui, RunSettings settings)
	{
		settings.DurationMs = UiFields.Steps(gui, "Time Limit", settings.DurationMs / 60000, RuleCode.ClockMinutes,
			MinutesName, "For Ends After: Time. How long the hunt runs until the clock hits zero.") * 60000;
		settings.Overtime = UiFields.Choice(gui, "Overtime", settings.Overtime, _yesNo, OnOffName,
			"On: when the clock hits zero mid-run, finish under the target to still take it. Off: the hunt is over the "
			+ "moment the clock hits zero.");
		settings.PenaltyTimeMs = UiFields.Steps(gui, "Skip Penalty", settings.PenaltyTimeMs / 1000,
			RuleCode.PenaltySeconds, seconds => seconds == 0 ? "Free" : SecondsName(seconds),
			$"What a skip costs off the clock. {string.Join(" ", GamemodeRules.Skips(settings))}") * 1000;
		settings.TargetBonusMs = UiFields.Steps(gui, "Time Gain", settings.TargetBonusMs / 1000, RuleCode.BonusSeconds,
			seconds => seconds == 0 ? "Off" : SecondsName(seconds),
			"The time a medal puts back on the clock, once a level.") * 1000;
		DrawRows(gui, settings.TargetBonusMs > 0, settings, BonusPreview, shown => DrawBonus(gui, shown));
	}

	/// <summary>The medal that earns the time gain, and how full the clock may get.</summary>
	private static void DrawBonus(ImGui gui, RunSettings settings)
	{
		settings.BonusMedal = UiFields.Choice(gui, "Gained By", settings.BonusMedal, RunSettings.Ladder,
			MedalChoiceName, MedalPicture, $"For Time Gain. The medal that puts the time back. {GamemodeRules.Bonus(settings)}");

		int start = settings.DurationMs / 60000;
		int cap = UiFields.Steps(gui, "Time Cap", settings.ClockCapMs / 60000, CapSteps(start),
			minutes => minutes == 0 ? "No cap" : MinutesName(minutes),
			"For Time Gain. The most the clock can hold. No cap lets it grow without a limit.");

		settings.ClockCapMs = cap <= 0 ? 0 : Math.Max(cap, start) * 60000;
	}

	/// <summary>
	///     The rows, grayed out unless <paramref name="enabled" />. Grayed out, they show a copy
	///     <paramref name="preview" /> makes, so nothing they show is written into the setup.
	/// </summary>
	private static void DrawRows(ImGui gui, bool enabled, RunSettings settings,
		Func<RunSettings, RunSettings> preview, Action<RunSettings> rows)
	{
		UiFields.BeginDisabled(gui, !enabled);

		try
		{
			rows(enabled ? settings : preview(settings));
		}
		finally
		{
			UiFields.EndDisabled(gui);
		}
	}

	private static RunSettings Copy(RunSettings settings)
	{
		return settings.Copy();
	}

	private static RunSettings RerollPreview(RunSettings settings)
	{
		RunSettings preview = settings.Copy();

		preview.Rerolls = _rerollStart;

		return preview;
	}

	private static RunSettings MultiplayerPreview(RunSettings settings)
	{
		RunSettings preview = settings.Copy();

		preview.Multiplayer = true;

		return preview;
	}

	/// <summary>The setup with the hour's clock a switched-on time limit starts with.</summary>
	private static RunSettings ClockPreview(RunSettings settings)
	{
		RunSettings preview = settings.Copy();

		SetClock(preview, true);

		return preview;
	}

	private static RunSettings BonusPreview(RunSettings settings)
	{
		RunSettings preview = settings.Copy();

		preview.TargetBonusMs = RuleCode.BonusSeconds[1] * 1000;

		return preview;
	}

	private static RunSettings EndPreview(RunSettings settings)
	{
		RunSettings preview = settings.Copy();

		preview.EndTargets = _endCountStart;
		preview.EndLevels = _endCountStart;

		return preview;
	}

	/// <summary>The setup as a playlist hunt, so the rule says what the playlist does once it is through.</summary>
	private static RunSettings PlaylistPreview(RunSettings settings)
	{
		RunSettings preview = settings.Copy();

		preview.RandomPlaylist = false;

		return preview;
	}

	private static Texture2D MedalPicture(HuntMedal medal)
	{
		return Plugin.Instance.Services.Medals.Of(medal);
	}

	/// <summary>A time limit switched on starts at the hour, with the Author Time Hunt's penalty.</summary>
	private static void SetClock(RunSettings setup, bool on)
	{
		setup.DurationMs = on ? _clockStartMs : 0;
		setup.PenaltyTimeMs = on ? _clockPenaltyMs : 0;
	}

	/// <summary>Whole minutes as minutes, anything else as seconds: "5 min", "90 s".</summary>
	private static string SecondsName(int seconds)
	{
		if (seconds < 60 || seconds % 60 != 0)
		{
			return $"{seconds} s";
		}

		return MinutesName(seconds / 60);
	}

	/// <summary>"45 min", "1 h 30 min", "24 h".</summary>
	private static string MinutesName(int minutes)
	{
		if (minutes < 60)
		{
			return $"{minutes} min";
		}

		return minutes % 60 == 0 ? $"{minutes / 60} h" : $"{minutes / 60} h {minutes % 60} min";
	}

	/// <summary>No cap, then every clock step from the start up.</summary>
	private static List<int> CapSteps(int start)
	{
		return [0, .. RuleCode.ClockMinutes.Where(minutes => minutes >= start)];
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

	private static string FinishPauseName(FinishPause pause)
	{
		return pause switch
		{
			FinishPause.AllCheckpoints => "All Checkpoints",
			FinishPause.Never => "Never",
			_ => "Finish Line"
		};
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

	/// <summary>The playlist in its own order, or shuffled anew for every run.</summary>
	private static void DrawOrder(ImGui gui, RunSettings setup)
	{
		setup.ShufflePlaylist = UiFields.Choice(gui, "Order", setup.ShufflePlaylist, _yesNo,
			shuffled => shuffled ? "Random" : "Playlist order",
			"Playlist order: the levels come as the playlist lists them. Random: shuffled anew for every run.");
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

	/// <summary>Which playlist the hunt drives, as a button that opens the picker for another.</summary>
	private void DrawPlaylistButton(ImGui gui, PlaylistSaveJSON playlist)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		UiFields.Describe(gui, row, "Playlist", "For a Playlist. The playlist the hunt drives. Press it to pick another.");

		if (!UiWidgets.IconButton(gui, row, UiIcon.Playlist, PlaylistLabel(playlist), Color.Style.Action.Skip,
			    !UiFields.Disabled))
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
}
