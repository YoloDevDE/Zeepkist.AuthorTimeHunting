using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.History;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.QuickEdit;
using AuthorTimeHunting.Recap;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Start;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     What the Screenshot Tour takes pictures of besides the Animation Test: the ATH Menu, the windows around a hunt, the
///     HUD Editor, every theme and the Hunt Bar in every place.
/// </summary>
public class ScreenshotDeck(ModServices services)
{
	/// <summary>How long a page of the menu takes to slide in.</summary>
	private const float _pageSeconds = 1.2f;

	/// <summary>How long the Hunt Bar takes to change its look.</summary>
	private const float _barSeconds = 0.8f;

	private const string _singleplayer = "normal";

	private const string _multiplayer = "community";

	private static readonly AthMenuPage[] _cards =
	[
		AthMenuPage.Root, AthMenuPage.Play, AthMenuPage.History, AthMenuPage.Trophies, AthMenuPage.HudEditor,
		AthMenuPage.Settings, AthMenuPage.Credits, AthMenuPage.Exit,
	];

	/// <summary>Without Lobby, which has next to nothing on it for a singleplayer hunt.</summary>
	private static readonly SetupTab[] _setupTabs =
	[
		SetupTab.Presets, SetupTab.Levels, SetupTab.Target, SetupTab.Clock, SetupTab.Skips, SetupTab.Save,
	];

	private static readonly RunBarPose[] _poses = [RunBarPose.Rest, RunBarPose.Controls, RunBarPose.Compact];

	private static readonly ZeepStyle[] _themes = (ZeepStyle[])Enum.GetValues(typeof(ZeepStyle));

	private static PluginConfig Config => Plugin.Instance.MyConfig;

	/// <summary>The ATH Menu during the made-up hunt, running and on a break.</summary>
	public IEnumerable<ScreenshotShot> CurrentHunt()
	{
		return
		[
			Page("Current Hunt", () => services.Menu.Show(AthMenuPage.Root, true)), Page(
				"Current Hunt Paused",
				() =>
				{
					services.AdjustUi.Sample.Simulate(HudSimulation.Break, services.Sounds);
					RunHudView.Clear();
				}
			),
		];
	}

	/// <summary>The HUD Editor, its Simulate window, and the settings of every HUD element.</summary>
	public IEnumerable<ScreenshotShot> HudEditor()
	{
		HudTarget[] targets = (HudTarget[])Enum.GetValues(typeof(HudTarget));

		return
		[
			Page("HUD Editor Simulate", () => services.HudSimulate.Shown = true),
			Page("HUD Editor", () => services.HudSimulate.Shown = false),
			.. targets.Select(target => Page($"HUD Editor {target}", () => services.HudPanel.Pick(target))),
		];
	}

	/// <summary>Every HUD window of a singleplayer hunt at once, then the same in every theme.</summary>
	public IEnumerable<ScreenshotShot> HudThemes()
	{
		return [Page("HUD", ShowWholeHud), .. _themes.Select(theme => Page($"Theme {theme} HUD", () => Wear(theme)))];
	}

	/// <summary>The Hunt Bar in every place its layouts have: at rest, with the Hunt Controls, compact, and with a message.</summary>
	public IEnumerable<ScreenshotShot> HuntBars()
	{
		return from layout in (HudLayout[])Enum.GetValues(typeof(HudLayout))
			from vertical in (HudVertical[])Enum.GetValues(typeof(HudVertical))
			from horizontal in (HudHorizontal[])Enum.GetValues(typeof(HudHorizontal))
			where RunBarPlacement.Allows(layout, vertical, horizontal)
			from shot in HuntBar(layout, vertical, horizontal)
			select shot;
	}

	public IEnumerable<ScreenshotShot> MenuThemes()
	{
		return _themes.Select(theme => Page(
				$"Theme {theme} Menu",
				() =>
				{
					Wear(theme);
					services.Menu.Show(AthMenuPage.Play, true);
					services.Menu.Play.OpenGamemode(services.Gamemodes.Resolve(_singleplayer));
				}
			)
		);
	}

	public IEnumerable<ScreenshotShot> Menus()
	{
		return
		[
			.. _cards.Select(page => Page($"Card {page}", () => services.Menu.Show(page, false))),
			.. services.Gamemodes.Groups.Where(group => group.Variants.Count > 0).Select(GroupOf),
			PlayShot("Play Custom", play => play.OpenKind(PlayKind.Custom)),
			.. _setupTabs.SelectMany(tab => Scrolled(SetupOf(tab, _singleplayer), tab == SetupTab.Save ? 3 : 2)),
			.. Scrolled(SetupOf(SetupTab.Lobby, _multiplayer), 2), PlayShot("Save Prompt", play => play.OpenSavePrompt()),
			Page("History", () => services.Menu.Show(AthMenuPage.History, true)), .. PastHunt(),
			.. Scrolled(Page("Trophies", () => services.Menu.Show(AthMenuPage.Trophies, true)), 4),
			.. Scrolled(SettingsOf(SettingsTab.General), 3), .. Scrolled(SettingsOf(SettingsTab.Sound), 3),
			SettingsOf(SettingsTab.Hotkeys),
			.. Scrolled(Page("Credits", () => services.Menu.Show(AthMenuPage.Credits, true)), 2),
		];
	}

	/// <summary>The game's pause menu with ATH's panels, and the question before Quit leaves a hunt.</summary>
	public IEnumerable<ScreenshotShot> PauseMenu(PauseMenuUI menu)
	{
		return
		[
			Page("Pause Menu", () => menu.Open(true)), Page(
				"Leave Prompt",
				() => services.LeavePrompt.Ask(
					menu,
					() =>
					{
					}
				)
			),
		];
	}

	/// <summary>The window a multiplayer hunt is set up in, and the one a hunt starts with, page by page.</summary>
	public IEnumerable<ScreenshotShot> StartWindows()
	{
		yield return Page(
			"ATH Lobby",
			() =>
			{
				services.Gamemodes.Pick(services.Gamemodes.Resolve(_multiplayer));
				services.LobbySetup.Open();
			}
		);

		yield return Page(
			"Start Guide 1",
			() =>
			{
				services.LobbySetup.Hide();
				services.Loading.ShowSample(services.Gamemodes.Resolve(_singleplayer), services.AdjustUi.Sample);
			}
		);

		for (int page = 1; page < services.Loading.Pages; page++)
		{
			int turned = page;
			string name = page == services.Loading.Pages - 1 ? "Intro Screen" : $"Start Guide {page + 1}";

			yield return Page(name, () => services.Loading.TurnTo(turned));
		}
	}

	private static ScreenshotShot Page(string name, Action show)
	{
		return new ScreenshotShot(
			name,
			_pageSeconds,
			() =>
			{
				UiScroll.Down = 0;
				show();
			}
		);
	}

	private static void Place(HudLayout layout, HudVertical vertical, HudHorizontal horizontal)
	{
		Config.RunBarLayout.Value = layout;
		Config.RunBarVertical.Value = vertical;
		Config.RunBarHorizontal.Value = horizontal;
		Config.RunBarOffsetX.Value = 0;
		Config.RunBarOffsetY.Value = 0;
	}

	/// <summary>The page from its top, and again further down until it was taken <paramref name="times" /> times.</summary>
	private static IEnumerable<ScreenshotShot> Scrolled(ScreenshotShot page, int times)
	{
		IEnumerable<ScreenshotShot> further = Enumerable.Range(1, times - 1)
			.Select(step => new ScreenshotShot($"{page.Name} {step + 1}", _pageSeconds, () => UiScroll.Down = step));

		return [page, .. further];
	}

	private static void ShowWholeHud()
	{
		Config.ShowRunBar.Value = true;
		Config.ShowLevelCard.Value = true;
		Config.ShowLevelCardMedals.Value = true;
		Config.Splits.Value = true;
		Config.ShowStopwatch.Value = true;
	}

	private static void Wear(ZeepStyle theme)
	{
		Config.ThemeOverride.Value = true;
		Config.Theme.Value = theme;
	}

	/// <summary>A category of the Play page with its first gamemode picked.</summary>
	private ScreenshotShot GroupOf(GamemodeGroup group)
	{
		return PlayShot($"Play {group.Name}", play => play.OpenGamemode(group.Variants[0]));
	}

	private IEnumerable<ScreenshotShot> HuntBar(HudLayout layout, HudVertical vertical, HudHorizontal horizontal)
	{
		string name = $"Hunt Bar {layout} {vertical} {horizontal}";

		return
		[
			.. _poses.Select(pose => new ScreenshotShot(
					$"{name} {pose}",
					_barSeconds,
					() =>
					{
						RunMessage.Clear();
						Place(layout, vertical, horizontal);
						services.RunOverlay.Pose = pose;
					}
				)
			),
			new ScreenshotShot(
				$"{name} Message",
				_barSeconds,
				() =>
				{
					services.RunOverlay.Pose = RunBarPose.Rest;
					RunMessage.Show("Free Skip", Color.Style.Skip.Free);
				}
			),
		];
	}

	/// <summary>The details of a hunt in the History, if there is one.</summary>
	private IEnumerable<ScreenshotShot> PastHunt()
	{
		RunRecord hunt = SampleRecap.Hunt();

		if (hunt == null)
		{
			return [];
		}

		return Scrolled(Page("History Hunt", () => services.Menu.ShowRecap(HistoryPage.Report(hunt))), 2);
	}

	private ScreenshotShot PlayShot(string name, Action<PlayPage> show)
	{
		return Page(
			name,
			() =>
			{
				services.Menu.Show(AthMenuPage.Play, true);
				show(services.Menu.Play);
			}
		);
	}

	private ScreenshotShot SettingsOf(SettingsTab tab)
	{
		return Page(
			$"Settings {tab}",
			() =>
			{
				services.Menu.Show(AthMenuPage.Settings, true);
				services.Menu.Settings.Open(tab);
			}
		);
	}

	private ScreenshotShot SetupOf(SetupTab tab, string gamemode)
	{
		return PlayShot(
			$"Setup {tab}",
			play =>
			{
				services.Gamemodes.Pick(services.Gamemodes.Resolve(gamemode));
				play.OpenTab(tab);
			}
		);
	}
}
