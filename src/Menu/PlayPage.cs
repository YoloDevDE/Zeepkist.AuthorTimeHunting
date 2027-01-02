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

	/// <summary>How often Paste Code reads the clipboard again to see whether it holds a rule code.</summary>
	private const float _clipboardCheckSeconds = 0.5f;

	/// <summary>The longest clipboard that is read as a code at all. A code of seven words is far shorter.</summary>
	private const int _longestCode = 200;

	/// <summary>The modes whose card shows the mod's official picture: the hunt as the picture shows it.</summary>
	private static readonly string[] _officialPictureModes = ["normal", "classic"];

	private static readonly SetupTab[] _setupTabs =
	[
		SetupTab.Presets, SetupTab.Lobby, SetupTab.Levels, SetupTab.Target, SetupTab.Clock, SetupTab.Skips, SetupTab.Save,
	];

	private static readonly PlayKind[] _kinds = [PlayKind.Singleplayer, PlayKind.Multiplayer, PlayKind.Custom];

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

	/// <summary>Whether Y or a right click asks to edit the gamemode of the row under the focus or the pointer.</summary>
	private static bool AsksToEdit(ImGui gui, ImRect row)
	{
		UiFocus.Listen(UiHotkey.Edit, "Edit");

		return UiFocus.PressedY(row) || (Input.GetMouseButtonDown(1) && UiPointer.IsOn(gui, row));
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
		gui.Canvas.Rect(new ImRect(row.X, row.Y, SetupRows.MarkWidth, row.H), SetupChanges.Accent);
		UiText.Left(gui, change.Label, Color.Style.Text.Muted, label);
		UiText.Left(gui, change.Now, Color.Style.Text.Strong, UiWidgets.Column(gui, values, 0, 2));
		UiText.Left(gui, $"was {change.Before}", SetupChanges.Accent, UiWidgets.Column(gui, values, 1, 2));
	}

	/// <summary>Every rule that is no longer the preset's: what it is now, and what the preset has.</summary>
	private static void DrawChanges(ImGui gui, GamemodeRegistry registry)
	{
		List<SetupChange> changes = SetupChanges.Of(registry.Setup, SetupRows.Preset);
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

	/// <summary>A mode still to come: grayed out, and a press does nothing.</summary>
	private static void DrawComingSoonRow(ImGui gui, ImRect rect, string label)
	{
		UiFields.BeginDisabled(gui, true);
		UiWidgets.MenuRow(gui, rect, label, Color.Style.Action.Restart, false, false);
		UiFields.EndDisabled(gui);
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

	/// <summary>Start Hunt among the rows, for the controller only.</summary>
	private static bool DrawPadStart(ImGui gui, RunSettings setup)
	{
		gui.AddSpacing(UiMetrics.Gap(gui));

		return UiFocus.PadInUse && DrawStart(gui, UiMetrics.CardRow(gui, StartHeight(gui)), setup);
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

	/// <summary>The rows of a tab with room between them and the folder's edges.</summary>
	private static void DrawRoomy(ImGui gui, Action rows)
	{
		float edge = UiMetrics.Gap(gui);

		gui.BeginIndent();
		UiBlock.Draw(gui, gui.GetLayoutWidth() - edge, rows);
		gui.EndIndent();
		gui.AddLayoutRect(gui.GetLayoutWidth(), edge);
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

	/// <summary>A run a quit or a lost connection left behind. No new hunt starts until it is resumed or stopped.</summary>
	private static void DrawUnfinishedRun(ImGui gui)
	{
		ModServices services = Plugin.Instance.Services;
		RunSnapshot saved = services.Snapshots.Saved;

		if (saved == null || services.SoloRun != null)
		{
			return;
		}

		SetupRows.Section(gui, "ATH HUNT DETECTED");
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

	/// <summary>The main hunt wears the author purple, every other group the one accent of the page.</summary>
	private static Color32 GroupAccent(GamemodeRegistry registry, GamemodeGroup group)
	{
		return ReferenceEquals(group, registry.Groups[0]) ? Color.Zeepkist.Medal.Author : Color.Style.Action.Skip;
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

		UiHold.Mention($"Hold {name}", !UiFocus.PadInUse && UiPointer.IsOn(gui, rect));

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

	private static string PasteNote(string copied)
	{
		if (copied == null)
		{
			return "Your clipboard holds no rule code. Copy one first, from a friend or from a shared gamemode.";
		}

		return $"Uses the rule code on your clipboard: {copied}.";
	}

	private static string PlaylistLabel(PlaylistSaveJSON playlist)
	{
		if (playlist == null)
		{
			return "Pick playlists or levels";
		}

		return $"Playlist: {playlist.name} ({playlist.levels.Count} {UiNumbers.Noun(playlist.levels.Count, "level")})";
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

	/// <summary>The lobby picked on one preset's card is the one the others start with too.</summary>
	private static void RememberLobby(GamemodeRegistry registry, ModeDetail shown)
	{
		if (!shown.Settings.Multiplayer || registry.All.All(preset => preset.Id != shown.Key))
		{
			return;
		}

		Plugin.Instance.MyConfig.HuntLobby.Value = shown.Settings.Lobby;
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
			SetupChanges.Of(registry.Setup, SetupRows.Preset)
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
		setup.RandomPlaylist = SetupRows.Choice(
			gui,
			"Levels",
			setup.RandomPlaylist,
			SetupRows.Preset.RandomPlaylist,
			SetupRows.YesNo,
			random => random ? "Random" : "Playlist",
			"Random: workshop levels drawn from a pool. Playlist: your saved playlists and single levels you picked."
		);

		if (!setup.RandomPlaylist)
		{
			ApplyPlaylist(setup);
		}

		SetupRows.DrawRows(gui, setup, setup.RandomPlaylist, rules => SetupLevelsTab.DrawRandomLevels(gui, rules));
		SetupRows.DrawRows(gui, setup, !setup.RandomPlaylist, rules => DrawPlaylistLevels(gui, rules));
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
		SetupRows.RoomyRow(gui, false, () => DrawPlaylistButton(gui, _appliedPlaylist));
		SetupLevelsTab.DrawPlaylistRules(gui, settings);
	}

	/// <returns>True when the levels were picked for a pressed playlist mode, which then starts.</returns>
	private bool DrawPlaylists(ImGui gui, RunSettings setup)
	{
		if (!_playlists.Draw(gui, () => SetupLevelsTab.DrawPlaylistRules(gui, setup), _startAfterPick))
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

		if (SetupRows.RoomyRow(gui, !registry.Setup.SameRules(SetupRows.Preset), () => DrawPresetName(gui, registry)))
		{
			registry.Pick(registry.Selected);
		}

		foreach (GamemodeGroup group in registry.Groups.Where(group => group.Variants.Count > 0))
		{
			SetupRows.Section(gui, group.Name.ToUpperInvariant());
			SetupRows.RoomyRow(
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
		SetupRows.Section(gui, "RULE CODE");
		SetupRows.RoomyRow(gui, false, () => DrawCodeInput(gui, registry));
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
		SetupRows.RoomyRow(gui, false, () => DrawSaving(gui, registry));
		SetupRows.RoomyRow(gui, false, () => DrawCopyCode(gui, registry.CodeOf(registry.Setup)));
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

		SetupRows.Section(gui, "YOUR GAMEMODES");

		foreach (SavedGamemode gamemode in saved)
		{
			SetupRows.RoomyRow(gui, false, () => DrawSavedRow(gui, registry, gamemode));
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
		List<SetupTab> changed = SetupChanges.Of(setup, SetupRows.Preset)
			.Select(change => SetupChanges.TabOf(change.Label))
			.ToList();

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
				SetupTargetTab.Draw(gui, setup);
				break;
			case SetupTab.Clock:
				SetupClockTab.Draw(gui, setup);
				break;
			case SetupTab.Skips:
				SetupSkipsTab.Draw(gui, setup);
				break;
			case SetupTab.Save:
				DrawSave(gui, registry);
				break;
			default:
				SetupLobbyTab.Draw(gui, setup);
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
