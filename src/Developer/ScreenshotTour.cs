using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Steamworks;
using Steamworks.Data;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Developer;

/// <summary>
///     Devmode's Screenshot Tour: brings up one UI of ATH after the other and has Steam take a picture of each. The menus
///     come first, then the HUD on a level in photo mode. Holding Escape ends it. The log names the pictures in order.
/// </summary>
public class ScreenshotTour(ModServices services)
{
	/// <summary>The rules of the made-up hunt.</summary>
	private const string _gamemode = "normal";

	/// <summary>How long the lobby and its level may take.</summary>
	private const float _levelSeconds = 180f;

	/// <summary>How long Steam may take for a picture.</summary>
	private const float _steamSeconds = 10f;

	/// <summary>How long a fresh soapbox takes to stand on the start, where photo mode can begin.</summary>
	private const float _spawnSeconds = 4f;

	/// <summary>The wait between two groups of animations, so no notification of one is on the pictures of the next.</summary>
	private const float _groupSeconds = 5f;

	private readonly ScreenshotDeck _deck = new(services);

	private readonly ScreenshotSettings _settings = new();

	private readonly PhotoStage _stage = new(services.PhotoLock);

	/// <summary>The name of the picture Steam is asked for, or null once it is there.</summary>
	private string _awaited;

	private int _taken;

	private AnimationDeck Animations => services.AnimationTest.Deck;

	public async void Start()
	{
		if (Developer.Photographing)
		{
			return;
		}

		if (!SteamUtils.IsOverlayEnabled)
		{
			FrogNotification.Error("The Screenshot Tour needs the Steam overlay");
			return;
		}

		SetupStep setup = new(services.Gamemodes.Selected, services.Gamemodes.Setup.Copy());

		Developer.Photographing = true;
		_taken = 0;
		_settings.Keep();
		_settings.MakeSolid();
		_settings.ShowOthersPanels();
		SteamScreenshots.OnScreenshotReady += OnTaken;
		Logger.LogInfo("ScreenshotTour: Started.");

		try
		{
			// The button is pressed in the middle of the menu's draw.
			await Task.Yield();
			await TakeAllAsync(_deck.Menus());
			await TakeAllAsync(_deck.MenuThemes());
			_settings.PutThemeBack();
			await TakeHudAsync();
			FrogNotification.Success($"Screenshot Tour done: {_taken} pictures");
		}
		catch (OperationCanceledException)
		{
			FrogNotification.Info($"Screenshot Tour stopped after {_taken} pictures");
		}
		catch (Exception e)
		{
			Logger.LogError($"ScreenshotTour: Failed after {_taken} pictures: {e.Message}\n{e.StackTrace}");
			FrogNotification.Error($"Screenshot Tour failed: {e.Message}");
		}
		finally
		{
			End(setup);
		}
	}

	private static Task PauseAsync(float seconds)
	{
		return UntilAsync(() => false, seconds);
	}

	/// <summary>Lets the game run on until <paramref name="ready" />. False when the time ran out first. Escape ends the tour.</summary>
	private static async Task<bool> UntilAsync(Func<bool> ready, float seconds)
	{
		float end = Time.unscaledTime + seconds;

		while (!ready() && Time.unscaledTime < end)
		{
			if (Input.GetKey(KeyCode.Escape))
			{
				throw new OperationCanceledException();
			}

			await Task.Yield();
		}

		return ready();
	}

	/// <summary>Takes everything down and puts the player's own rules back into the setup.</summary>
	private void End(SetupStep setup)
	{
		Developer.Photographing = false;
		SteamScreenshots.OnScreenshotReady -= OnTaken;
		_awaited = null;
		UiScroll.Down = 0;
		_settings.PutAllBack();
		services.RunOverlay.Pose = RunBarPose.Live;
		services.Menu.Visible = false;
		services.LobbySetup.Hide();
		services.Loading.Hide();
		services.Gamemodes.Restore(setup);
		_stage.Leave();
		services.HudSimulate.Shown = true;

		if (!services.AdjustUi.Visible)
		{
			return;
		}

		services.AdjustUi.Testing = true;
		services.AdjustUi.Finish();
	}

	/// <summary>Steam names its files by the PC's own time, so the log does too.</summary>
	private void OnTaken(Screenshot picture)
	{
		if (_awaited == null)
		{
			return;
		}

		_taken++;
		picture.SetLocation(_awaited);
		Logger.LogInfo($"ScreenshotTour: {_taken:000} | {DateTime.Now:yyyyMMddHHmmss} | {_awaited}");
		_awaited = null;
	}

	private ScreenshotShot ShotOf(AnimationEntry entry)
	{
		return new ScreenshotShot($"{entry.Group} {entry.Label}", entry.Seconds, () => Animations.Play(entry));
	}

	private async Task TakeAllAsync(IEnumerable<ScreenshotShot> shots)
	{
		foreach (ScreenshotShot shot in shots)
		{
			await TakeAsync(shot);
		}
	}

	private async Task TakeAnimationsAsync()
	{
		IEnumerable<IGrouping<AnimationGroup, AnimationEntry>> groups = Animations.Entries
			.Where(entry => entry != Animations.StartLights)
			.GroupBy(entry => entry.Group);

		foreach (IGrouping<AnimationGroup, AnimationEntry> group in groups)
		{
			await TakeAllAsync(group.Select(ShotOf));
			await PauseAsync(_groupSeconds);
		}
	}

	/// <summary>Brings the UI up, waits for its animation and then for Steam, which takes the picture of a frame to come.</summary>
	private async Task TakeAsync(ScreenshotShot shot)
	{
		shot.Show();
		await PauseAsync(shot.Seconds);
		_awaited = shot.Name;
		SteamScreenshots.TriggerScreenshot();

		if (await UntilAsync(() => _awaited == null, _steamSeconds))
		{
			return;
		}

		throw new TimeoutException("Steam took no picture");
	}

	/// <summary>
	///     The start lights need a soapbox on the start, and the pause menu has other buttons in photo mode. Everything after
	///     them is taken in it.
	/// </summary>
	private async Task TakeHudAsync()
	{
		UiScroll.Down = 0;
		services.Menu.Visible = false;
		services.Gamemodes.Pick(services.Gamemodes.Resolve(_gamemode));
		AthRequests.TestAnimations();

		if (!await UntilAsync(() => services.AdjustUi.Visible && GameStateObserver.IsRacing, _levelSeconds))
		{
			throw new TimeoutException("no level came up");
		}

		await PauseAsync(_spawnSeconds);
		await TakeAsync(ShotOf(Animations.StartLights));
		await TakePauseMenuAsync();
		await PauseAsync(_spawnSeconds);

		if (!_stage.Enter())
		{
			throw new InvalidOperationException("the game refused photo mode");
		}

		await TakeAnimationsAsync();
		Animations.Stop();
		await TakeAllAsync(_deck.CurrentHunt());
		services.Menu.Visible = false;
		Animations.Stop();
		await TakeAllAsync(_deck.StartWindows());
		services.Loading.Hide();
		await TakeAllAsync(_deck.HudThemes());
		_settings.PutThemeBack();
		services.AdjustUi.Testing = false;
		await TakeAllAsync(_deck.HudEditor());
		services.HudPanel.Close();
		services.AdjustUi.Testing = true;
		await TakeAllAsync(_deck.HuntBars());
	}

	private async Task TakePauseMenuAsync()
	{
		PauseMenuUI menu = Object.FindObjectOfType<PauseMenuUI>(true);

		try
		{
			await TakeAllAsync(_deck.PauseMenu(menu));
		}
		finally
		{
			menu.Close(true);
		}
	}
}
