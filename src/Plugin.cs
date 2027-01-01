using System;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Developer;
using AuthorTimeHunting.Menu;
using AuthorTimeHunting.Ranking;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx;
using HarmonyLib;
using ZeepSDK.ChatCommands;
using ZeepSDK.Settings;
using ZeepSDK.UI;

namespace AuthorTimeHunting;

/// <summary>
///     The BepInEx entry point. It wires the mod up while the Enabled setting is on and takes it all down again
///     when it goes off, without a restart.
/// </summary>
[BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
[BepInDependency("ZeepSDK")]
public class Plugin : BaseUnityPlugin
{
	private const string _toastTag = "ATH";

	private readonly CommandAth _athCommand = new();

	private readonly CommandAthDuelAccept _duelAcceptCommand = new();

	private readonly CommandAthDuel _duelCommand = new();

	private readonly CommandAthStart _startCommand = new();

	private Harmony _harmony;

	private AthMasterController _masterStateMachine;

	private Plugin()
	{
		Util.Logger.Initialize(Logger);
		FrogNotification.Initialize(_toastTag);
		Instance = this;
	}

	public static Plugin Instance { get; private set; }

	public PluginConfig MyConfig { get; private set; }

	/// <summary>Everything the mod runs on, or null while it is turned off.</summary>
	public ModServices Services { get; private set; }

	private void Awake()
	{
		Developer.Developer.Load(this);
		ProgressArchive.MoveOnce(Config);
		ProgressVault.BackUpDaily(Config);
		MyConfig = new PluginConfig(Developer.Developer.Config(Config));
		ConfigureSettingsTabs();
		InitializeHarmony();

		Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
	}

	private void Update()
	{
		FollowEnabled();
		Services?.NoteKeys();
		SampleFrameCost();
		LiveRankingMedals.Refresh();
		RankingMotion.Animate();
	}

	/// <summary>The drawers stay: ZeepSDK goes down together with the mods and may already be gone here.</summary>
	private void OnDestroy()
	{
		TurnOff();
		_harmony?.UnpatchSelf();
		_harmony = null;
	}

	/// <summary>
	///     The setting is followed here rather than when it changes, because it can be changed from inside one of
	///     the windows that turning ATH off takes away.
	/// </summary>
	private void FollowEnabled()
	{
		bool enabled = MyConfig.Enabled.Value;

		if (enabled == (Services != null))
		{
			return;
		}

		if (enabled)
		{
			TurnOn();
			return;
		}

		RemoveDrawers();
		TurnOff();
	}

	private void TurnOn()
	{
		Services = new ModServices();
		AddDrawers();
		CommandAth.CommandTrigger += Services.Menu.Toggle;
		Services.PlayMenu.Listen();
		Services.PrepareNextHunt();
		ChatCommandApi.RegisterLocalChatCommand(_athCommand);
		ChatCommandApi.RegisterLocalChatCommand(_startCommand);
		ChatCommandApi.RegisterLocalChatCommand(_duelCommand);
		ChatCommandApi.RegisterLocalChatCommand(_duelAcceptCommand);
		_masterStateMachine = new AthMasterController(Services);
		_masterStateMachine.Init();
		Services.GameState.LocationChanged += Services.Sounds.Prepare;

		Logger.LogInfo("ATH is on.");
	}

	/// <summary>Ends a running hunt first, so the game gets its own HUD and sound back before ATH lets go of it.</summary>
	private void TurnOff()
	{
		if (Services == null)
		{
			return;
		}

		_masterStateMachine.Dispose();
		_masterStateMachine = null;
		Services.GameState.LocationChanged -= Services.Sounds.Prepare;
		ChatCommandApi.UnregisterLocalChatCommand(_athCommand);
		ChatCommandApi.UnregisterLocalChatCommand(_startCommand);
		ChatCommandApi.UnregisterLocalChatCommand(_duelCommand);
		ChatCommandApi.UnregisterLocalChatCommand(_duelAcceptCommand);
		CommandAth.CommandTrigger -= Services.Menu.Toggle;
		Services.ReleaseController();
		Services.PlayMenu.Dispose();
		Services.PauseMenu.Dispose();
		Services.Stay.Dispose();
		Services.ReplaySaves.Flush();
		Services.Snapshots.Flush();
		Services.LobbySnapshots.Flush();
		Services.Silence.Restore();
		Services.RaceTime.Dispose();
		Services.Sounds.Dispose();
		Services.Loading.Dispose();
		Services.Thumbnail.Dispose();
		Services.MenuBackground.Dispose();
		Services.MenuPattern.Dispose();
		Services.WorldRecordMedal.Dispose();
		Services.SurvivalMedal.Dispose();
		Services.Medals.Dispose();
		Services.Avatar.Dispose();
		Services.Prompts.Dispose();
		UiIconAtlas.Release();
		Services.Finishes.Dispose();
		Services.Duel.Dispose();
		Services.Link.Dispose();
		Services.Watch.Dispose();
		Services.GameState.Dispose();
		Services.Trace.Dispose();
		Services.Health.Dispose();
		Services.WorkshopDownloads.Dispose();
		Services = null;

		Logger.LogInfo("ATH is off.");
	}

	/// <summary>Only measured while Devmode shows the numbers.</summary>
	private void SampleFrameCost()
	{
		if (Services == null || !Developer.Developer.ShowDebugInfo)
		{
			return;
		}

		Services.FrameCost.Sample();
	}

	private void AddDrawers()
	{
		foreach (TimedDrawer drawer in Services.FrameCost.Drawers)
		{
			UIApi.AddZeepGUIDrawer(drawer);
		}

		UIApi.AddZeepGUIDrawer(Services.UiSwitch);
		UIApi.AddToolbarDrawer(Services.Toolbar);
	}

	private void RemoveDrawers()
	{
		foreach (TimedDrawer drawer in Services.FrameCost.Drawers)
		{
			UIApi.RemoveZeepGUIDrawer(drawer);
		}

		UIApi.RemoveZeepGUIDrawer(Services.UiSwitch);
		UIApi.RemoveToolbarDrawer(Services.Toolbar);
	}

	/// <summary>
	///     The game's mod settings show ATH in the same tabs as the ATH Menu's Settings page. As a list of drawers, since
	///     ZeepSDK puts every config section without a tab under the tabs otherwise.
	/// </summary>
	private void ConfigureSettingsTabs()
	{
		SettingsApi.RegisterModSettingsDrawers(this, context => [context.CreateTabbedSectionsDrawer(AddTabs)]);
	}

	private static void AddTabs(ModSettingsTabsBuilder builder)
	{
		foreach (SettingsTab tab in Enum.GetValues(typeof(SettingsTab)))
		{
			builder.Tab(tab.ToString()).Drawer(new SettingsTabDrawer(tab));
		}
	}

	private void InitializeHarmony()
	{
		_harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
		_harmony.PatchAll();
	}
}
