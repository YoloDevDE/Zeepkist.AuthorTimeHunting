using FMOD;
using FMOD.Studio;
using FMODUnity;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Service;

/// <summary>
///     Keeps the game quiet while the mod builds the lobby the hunt runs in.
///     Mutes FMOD's master bus instead of the volume, so the player's settings stay untouched.
/// </summary>
public class LobbySilence
{
	private const string _masterBus = "bus:/";

	private bool _muted;

	/// <summary>Whether the whole game is muted, by ATH or by anything else, like another mod.</summary>
	public static bool IsGameMuted()
	{
		Bus bus = MasterBus();

		return bus.isValid() && bus.getMute(out bool muted) == RESULT.OK && muted;
	}

	/// <summary>A game somebody else muted already is left to them, so <see cref="Restore" /> does not unmute it.</summary>
	public void Silence()
	{
		if (IsGameMuted())
		{
			return;
		}

		Mute(true);
	}

	public void Restore()
	{
		if (!_muted)
		{
			return;
		}

		Mute(false);
	}

	private void Mute(bool mute)
	{
		Bus bus = MasterBus();

		if (!bus.isValid())
		{
			Logger.LogWarning("LobbySilence: No master bus to mute.");

			return;
		}

		bus.setMute(mute);
		_muted = mute;
	}

	/// <summary>The bus every sound of the game runs through. Not valid while FMOD is not up.</summary>
	private static Bus MasterBus()
	{
		if (!RuntimeManager.IsInitialized)
		{
			return default;
		}

		RuntimeManager.StudioSystem.getBus(_masterBus, out Bus bus);

		return bus;
	}
}
