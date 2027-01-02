using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Developer;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.Sound;
using AuthorTimeHunting.Trophies;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx.Configuration;
using Imui.Core;
using UnityEngine;
using ZeepSDK.Settings;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The rows of every settings tab. The ATH Menu and the game's mod settings both draw these, so the two always
///     show the same settings in the same words.
/// </summary>
public static class SettingsRows
{
	public const string EnabledLabel = "Author Time Hunting";

	private const int _voteStep = 5;

	private static readonly TrophyAnimation[] _trophyAnimations =
	[
		TrophyAnimation.Always, TrophyAnimation.WhenOneIsNew, TrophyAnimation.OnlyNew, TrophyAnimation.NewOrEpic,
		TrophyAnimation.OnlyEpic, TrophyAnimation.Never,
	];

	private static readonly AutoskipMode[] _autoskips = [AutoskipMode.OnRespawn, AutoskipMode.OnSuccess, AutoskipMode.Disabled];

	private static readonly bool[] _introStarts = [true, false];

	private static readonly AthLogLevel[] _logLevels =
	[
		AthLogLevel.Debug, AthLogLevel.Info, AthLogLevel.Warning, AthLogLevel.Error, AthLogLevel.Fatal,
	];

	private static readonly PauseMenuButtonMode[] _pauseMenuButtons =
	[
		PauseMenuButtonMode.Always, PauseMenuButtonMode.OnlyOnHunt, PauseMenuButtonMode.OnlyAsHost,
		PauseMenuButtonMode.OnlyInOnline, PauseMenuButtonMode.Disabled,
	];

	public static string AutoskipName(AutoskipMode mode)
	{
		return mode switch
		{
			AutoskipMode.OnRespawn => "On Respawn",
			AutoskipMode.OnSuccess => "On Success",
			_ => "Disabled",
		};
	}

	public static void Draw(ImGui gui, SettingsTab tab)
	{
		PluginConfig config = Plugin.Instance.MyConfig;

		switch (tab)
		{
			case SettingsTab.Sound:
				SoundControls.Draw(gui, config);
				return;
			case SettingsTab.Hotkeys:
				DrawHotkeys(gui, config);
				return;
			case SettingsTab.Developer:
				DrawDeveloper(gui, config);
				return;
			default:
				DrawGeneral(gui, config);
				return;
		}
	}

	/// <summary>How much of the lobby has to vote, by how big it is.</summary>
	public static void DrawVotesNeeded(ImGui gui, PluginConfig config)
	{
		UiFields.Resettable(
			gui,
			[config.SmallLobbyVotes],
			() => UiFields.Slider(
				gui,
				"Votes, Small Lobby",
				config.SmallLobbyVotes,
				_voteStep,
				PluginConfig.MinVotePercent,
				PluginConfig.MaxVotePercent,
				"%"
			)
		);
		UiFields.Resettable(
			gui,
			[config.BigLobbyVotes],
			() => UiFields.Slider(
				gui,
				"Votes, Big Lobby",
				config.BigLobbyVotes,
				_voteStep,
				PluginConfig.MinVotePercent,
				PluginConfig.MaxVotePercent,
				"%"
			)
		);
		UiFields.Resettable(
			gui,
			[config.BigLobbyPlayers],
			() => UiFields.Slider(
				gui,
				"Big Lobby From",
				config.BigLobbyPlayers,
				1,
				PluginConfig.MinBigLobby,
				PluginConfig.MaxBigLobby,
				" players"
			)
		);
	}

	public static string PauseMenuButtonName(PauseMenuButtonMode mode)
	{
		return mode switch
		{
			PauseMenuButtonMode.Always => "Show Always",
			PauseMenuButtonMode.OnlyOnHunt => "Only on a Hunt",
			PauseMenuButtonMode.OnlyAsHost => "Only as Host",
			PauseMenuButtonMode.OnlyInOnline => "Only Online",
			_ => "Disabled",
		};
	}

	private static void DrawDeveloper(ImGui gui, PluginConfig config)
	{
		UiFields.Group(gui, "LOGGING");
		UiFields.Resettable(
			gui,
			[config.LogLevel],
			() => config.LogLevel.Value = UiFields.Dropdown(
				gui,
				"Log Level",
				config.LogLevel.Value,
				_logLevels,
				level => level.ToString(),
				config.LogLevel.Description.Description
			)
		);
		Switch(gui, "Debug Whispers", config.DebugWhispers);
		DevModeSettings.DrawTesting(gui);
		DevModeSettings.Draw(gui);
		UiFields.Group(gui, "BACKEND   do not touch unless you know what you are doing");
		UiFields.Resettable(gui, [config.GraphQlUrl], () => UiFields.Text(gui, "GraphQL URL", config.GraphQlUrl));
		UiFields.Resettable(gui, [config.GtrUrl], () => UiFields.Text(gui, "GTR URL", config.GtrUrl));
	}

	private static void DrawGeneral(ImGui gui, PluginConfig config)
	{
		UiFields.Group(gui, "THEME");
		HudWindowEditor.DrawThemeOverride(gui);
		DrawHudEditorButton(gui);

		UiFields.Group(gui, "START PROCEDURE");
		UiFields.Resettable(
			gui,
			[config.Autostart],
			() => config.Autostart.Value = UiFields.Choice(
				gui,
				"ATH Intro Screen",
				config.Autostart.Value,
				_introStarts,
				auto => auto ? "Auto Start" : "Manual Start",
				config.Autostart.Description.Description
			)
		);
		UiFields.Resettable(
			gui,
			[config.AutostartSeconds],
			() => UiFields.Slider(
				gui,
				"Intro Screen Countdown",
				config.AutostartSeconds,
				5,
				PluginConfig.MinAutostartSeconds,
				PluginConfig.MaxAutostartSeconds,
				" s"
			)
		);
		Switch(gui, "Show Tutorial", config.ShowTutorial);

		UiFields.Group(gui, "GAMEPLAY");
		UiFields.Resettable(
			gui,
			[config.Autoskip],
			() => config.Autoskip.Value = UiFields.Dropdown(
				gui,
				"Autoskip",
				config.Autoskip.Value,
				_autoskips,
				AutoskipName,
				config.Autoskip.Description.Description
			)
		);
		Switch(gui, "Autorespawn on Medal Miss", config.Autorespawn);

		UiFields.Group(gui, "PAUSE MENU");
		UiFields.Resettable(
			gui,
			[config.PauseMenuButton],
			() => config.PauseMenuButton.Value = UiFields.Dropdown(
				gui,
				"Show \"ATH Menu\" Button",
				config.PauseMenuButton.Value,
				_pauseMenuButtons,
				PauseMenuButtonName,
				config.PauseMenuButton.Description.Description
			)
		);
		Switch(gui, "Show Hunt Buttons", config.PauseMenuHuntButtons);

		UiFields.Group(gui, "MAIN MENU");
		Switch(gui, "ATH Button on Play Game", config.ShowPlayMenuButton);

		UiFields.Group(gui, "RECAP");
		UiFields.Resettable(
			gui,
			[config.TrophyAnimation],
			() => config.TrophyAnimation.Value = UiFields.Dropdown(
				gui,
				"Trophy Animation",
				config.TrophyAnimation.Value,
				_trophyAnimations,
				TrophyAnimationName,
				config.TrophyAnimation.Description.Description
			)
		);
		Switch(gui, "Skip to Recap Button", config.RecapSkip);
		Switch(gui, "Next Tier Button", config.RecapNextTier);

		UiFields.Group(gui, "TROPHIES");
		Switch(gui, "Reveal Mythics", config.RevealMythics);

		UiFields.Group(gui, "SHARE");
		Switch(gui, "Save Shared Pictures", config.SaveSharedPictures);

		DrawVoteSkip(gui, config);
	}

	private static void DrawHotkeys(ImGui gui, PluginConfig config)
	{
		UiFields.Group(gui, "MENUS");
		Key(gui, "ATH Menu", config.AthMenuKey);
		Key(gui, "HUD Editor", config.HudEditorKey);
		Key(gui, "Hide ATH UI", config.HideUiKey);

		UiFields.Group(gui, "DURING A HUNT");
		Key(gui, "Pause / Resume", config.PauseKey);
		Key(gui, "Skip", config.SkipKey);
		Key(gui, "Broken Skip", config.BrokenKey);
		Key(gui, "Restart Hunt (Hold)", config.RestartKey);
		Key(gui, "Stop Hunt (Hold)", config.StopKey);
		Key(gui, "Autoskip", config.AutoskipKey);
		Key(gui, "Autorespawn on Medal Miss", config.AutorespawnKey);
	}

	/// <summary>Everything else about the HUD is set up in the HUD Editor. The game's mod settings make room for it.</summary>
	private static void DrawHudEditorButton(ImGui gui)
	{
		ImRect row = UiMetrics.ButtonRow(gui);

		if (!UiHold.Button(
			    gui,
			    row,
			    "Hold Open HUD Editor to open it",
			    UiHold.StartSeconds,
			    () => UiWidgets.IconButton(gui, row, UiIcon.Sliders, "Open HUD Editor", Color.Style.Action.Resume)
		    ))
		{
			return;
		}

		SettingsApi.CloseModSettings();
		AthRequests.AdjustUi();
	}

	/// <summary>Whether ATH runs the vote skip in the hunts the player hosts. Without it there is nothing to set.</summary>
	private static void DrawVoteSkip(ImGui gui, PluginConfig config)
	{
		UiFields.Group(gui, "VOTE SKIP   in the multiplayer hunts you host");
		Switch(gui, "Enable Vote Skip", config.EnableVoteSkip);

		if (!config.EnableVoteSkip.Value)
		{
			return;
		}

		DrawVotesNeeded(gui, config);
	}

	private static void Key(ImGui gui, string label, ConfigEntry<KeyCode> entry)
	{
		UiFields.Resettable(gui, [entry], () => UiFields.Key(gui, label, entry));
	}

	private static void Switch(ImGui gui, string label, ConfigEntry<bool> entry)
	{
		UiFields.Resettable(
			gui,
			[entry],
			() => entry.Value = UiFields.Switch(gui, label, entry.Value, entry.Description.Description)
		);
	}

	private static string TrophyAnimationName(TrophyAnimation animation)
	{
		return animation switch
		{
			TrophyAnimation.WhenOneIsNew => "When One Is New",
			TrophyAnimation.OnlyNew => "Only New Ones",
			TrophyAnimation.NewOrEpic => "New or Epic+",
			TrophyAnimation.OnlyEpic => "Only Epic+",
			_ => animation.ToString(),
		};
	}
}
