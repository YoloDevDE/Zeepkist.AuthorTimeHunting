using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Master.StateMachine;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using BepInEx;
using HarmonyLib;
using ZeepSDK.ChatCommands;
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
		MyConfig = new PluginConfig(Config);
		InitializeHarmony();

		Logger.LogInfo($"Plugin {MyPluginInfo.PLUGIN_GUID} is loaded!");
	}

	/// <summary>
	///     The setting is followed here rather than when it changes, because it can be changed from inside one of
	///     the windows that turning ATH off takes away.
	/// </summary>
	private void Update()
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

		TurnOff();
	}

	private void OnDestroy()
	{
		TurnOff();
		_harmony?.UnpatchSelf();
		_harmony = null;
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
		_masterStateMachine = new AthMasterController(Services);
		_masterStateMachine.Init();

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
		ChatCommandApi.UnregisterLocalChatCommand(_athCommand);
		ChatCommandApi.UnregisterLocalChatCommand(_startCommand);
		CommandAth.CommandTrigger -= Services.Menu.Toggle;
		Services.PlayMenu.Dispose();
		Services.Silence.Restore();
		RemoveDrawers();
		Services.RaceTime.Dispose();
		Services.Sounds.Dispose();
		Services.Loading.Dispose();
		Services.Thumbnail.Dispose();
		Services.MenuBackground.Dispose();
		Services.Medals.Dispose();
		UiIconAtlas.Release();
		Services.GameState.Dispose();
		Services.Trace.Dispose();
		Services.Health.Dispose();
		Services.WorkshopDownloads.Dispose();
		Services = null;

		Logger.LogInfo("ATH is off.");
	}

	private void AddDrawers()
	{
		UIApi.AddZeepGUIDrawer(Services.RunOverlay);
		UIApi.AddZeepGUIDrawer(Services.LevelCard);
		UIApi.AddZeepGUIDrawer(Services.LevelSummary);
		UIApi.AddZeepGUIDrawer(Services.Results);
		UIApi.AddZeepGUIDrawer(Services.Help);
		UIApi.AddZeepGUIDrawer(Services.Welcome);
		UIApi.AddZeepGUIDrawer(Services.Menu);
		UIApi.AddZeepGUIDrawer(Services.Status);
		UIApi.AddZeepGUIDrawer(Services.Debug);
		UIApi.AddZeepGUIDrawer(Services.Loading);
		UIApi.AddZeepGUIDrawer(Services.Recovery);
		UIApi.AddToolbarDrawer(Services.Toolbar);
		UIApi.AddToolbarDrawer(Services.DebugToolbar);
	}

	private void RemoveDrawers()
	{
		UIApi.RemoveZeepGUIDrawer(Services.RunOverlay);
		UIApi.RemoveZeepGUIDrawer(Services.LevelCard);
		UIApi.RemoveZeepGUIDrawer(Services.LevelSummary);
		UIApi.RemoveZeepGUIDrawer(Services.Results);
		UIApi.RemoveZeepGUIDrawer(Services.Help);
		UIApi.RemoveZeepGUIDrawer(Services.Welcome);
		UIApi.RemoveZeepGUIDrawer(Services.Menu);
		UIApi.RemoveZeepGUIDrawer(Services.Status);
		UIApi.RemoveZeepGUIDrawer(Services.Debug);
		UIApi.RemoveZeepGUIDrawer(Services.Loading);
		UIApi.RemoveZeepGUIDrawer(Services.Recovery);
		UIApi.RemoveToolbarDrawer(Services.Toolbar);
		UIApi.RemoveToolbarDrawer(Services.DebugToolbar);
	}

	private void InitializeHarmony()
	{
		_harmony = new Harmony(MyPluginInfo.PLUGIN_GUID);
		_harmony.PatchAll();
	}
}
