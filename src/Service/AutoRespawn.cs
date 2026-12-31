using System;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.Service;

/// <summary>Autorespawn: respawns the player once the attempt is too slow for every medal that still counts.</summary>
public static class AutoRespawn
{
	/// <summary>The smallest step a time is shown in, in seconds: this much over the last medal is too late.</summary>
	private const double _overSeconds = 0.001d;

	/// <summary>
	///     Respawns when it is due, not in photo mode and not in a menu. A crash alone is no reason: a wreck can still
	///     fall into the finish. The game calls the round ended then, but its run timer goes on.
	/// </summary>
	public static void Check(AthCtx ctx)
	{
		if (!Plugin.Instance.MyConfig.Autorespawn.Value || !IsTooLate(ctx) || GameStateObserver.IsGamePaused)
		{
			return;
		}

		double time = GameStateObserver.RunTime;

		if (!Respawn())
		{
			return;
		}

		Logger.LogInfo($"AutoRespawn: Too slow for every medal at {time:F3} s, respawned.");
	}

	/// <summary>Starts the level over. False in photo mode, and right after the last respawn.</summary>
	public static bool Respawn()
	{
		GameMaster master = PlayerManager.Instance.currentMaster;

		if (master.isPhotoMode || master.IsRestartDebounce(nameof(AutoRespawn)))
		{
			return false;
		}

		master.RestartLevel();

		return true;
	}

	/// <summary>Whether the attempt still runs and can take no medal any more. A level already taken is driven freely.</summary>
	private static bool IsTooLate(AthCtx ctx)
	{
		Level level = ctx.CurrentLevel;
		double slowest = SlowestMedal(ctx.Settings, level);

		if (level.TargetBeaten || slowest <= 0d || ctx.LastRunTime >= 0d)
		{
			return false;
		}

		return GameStateObserver.RunTime >= slowest + _overSeconds;
	}

	/// <summary>
	///     The slowest of the target, the medal that skips for free, and the one that puts time back on the clock while
	///     that is still to be had. On some levels the free skip is faster than the target.
	/// </summary>
	private static double SlowestMedal(RunSettings settings, Level level)
	{
		double slowest = Math.Max(level.TargetTime, level.SkipTime);

		if (!settings.Timed || settings.TargetBonusMs <= 0 || level.HasBonus)
		{
			return slowest;
		}

		return Math.Max(slowest, level.BonusTime);
	}
}
