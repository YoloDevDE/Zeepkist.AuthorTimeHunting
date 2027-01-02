using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepSDK.Level;

namespace AuthorTimeHunting.Community.States;

/// <summary>
///     The lobby races a level. Every new time under the target is a medal; the level advance the host picked
///     decides when the next level comes. The clock running out ends the hunt - with overtime only once nobody can
///     take the target on the attempt they are on anymore, or somebody does.
/// </summary>
public class StateCommunityRacing(CommunityController controller) : CommunityState(controller)
{
	private CommunityCtx Ctx => Community.Ctx;

	public override void Enter()
	{
		LevelScriptableObject level = LevelApi.CurrentLevel;

		Ctx.StartLevel(level, Community.RandomLevels.Drawn(level.UID));
		Community.Leaderboard.NewLevel();
		Community.Broadcast.LevelStarted();
		Community.Lineup.Prepare();
		Community.Broadcast.Refresh(Community.Lineup.Upcoming());
	}

	public override void Exit()
	{
		Ctx.FollowRace(false);
	}

	public override void OnLeaderboardUpdated()
	{
		List<CommunityScore> taken = Ctx.TakeMedals();

		if (Ctx.Sniping)
		{
			Community.Leaderboard.Sniped(taken);
		}

		Community.Leaderboard.OnLeaderboardUpdated();

		foreach (CommunityScore score in taken)
		{
			bool opensSnipe = Ctx.Settings.HasSnipe && Ctx.SnipeEndsAt == null && !MovesOnByQuota();

			if (opensSnipe)
			{
				Ctx.SnipeEndsAt = Ctx.LevelPlayed + TimeSpan.FromSeconds(Ctx.Settings.SnipeSeconds);
			}

			Community.Broadcast.MedalTaken(score, opensSnipe);
		}

		if (Ctx.PayBonus())
		{
			Community.Broadcast.BonusPaid();
		}
	}

	/// <summary>
	///     Another level than the hunt's: the game's own skip or a vote skip went on to the level waiting next, or the
	///     host skipped to one by hand. A level the hunt already had sends the lobby on to the next one.
	/// </summary>
	public override void OnLevelLoaded(LevelScriptableObject loaded, int index)
	{
		if (CommunityController.IsSame(loaded, Ctx.LevelUid, Ctx.LevelName))
		{
			return;
		}

		if (Community.Lineup.IsNext(loaded))
		{
			Logger.LogInfo($"StateCommunityRacing: The lobby skipped on to '{loaded.Name}', the level waiting next.");
			Community.FollowLobby(index);
			return;
		}

		if (Ctx.WasPlayed(loaded.UID))
		{
			Logger.LogInfo($"StateCommunityRacing: The lobby is on '{loaded.Name}', moving it on to the next level.");
			Community.LeaveLevel();
			return;
		}

		Logger.LogInfo($"StateCommunityRacing: The host skipped to '{loaded.Name}' by hand, the hunt takes it.");
		Community.FollowLobby(index);
	}

	public override void Update()
	{
		Ctx.FollowRace(GameStateObserver.IsRacing && !Ctx.Paused);
		Community.Leaderboard.Update();

		if ((Ctx.IsTimeOver || Ctx.Overtime) && !HoldsOvertime())
		{
			Community.ScoreLevel();
			Controller.TransitionTo(new StateCommunityOver(Community));
			return;
		}

		if (ShouldAdvance())
		{
			Community.LeaveLevel();
			return;
		}

		Community.Broadcast.Refresh(Community.Lineup.Upcoming());
	}

	/// <summary>
	///     With overtime on, the hunt holds past the clock until the youngest attempt has had the target's time. A medal
	///     taken in overtime is the hunt's last.
	/// </summary>
	private bool HoldsOvertime()
	{
		if (!Ctx.Settings.Overtime || Ctx.LevelTaken)
		{
			return false;
		}

		if (Ctx.IsEnding)
		{
			return !Ctx.HasEnded;
		}

		Ctx.StartOvertime(RunTimes());

		if (Ctx.Overtime)
		{
			Community.Broadcast.OvertimeStarted();
		}

		return true;
	}

	/// <summary>
	///     Whether enough of the lobby has the medal: a number of players, or a share of the lobby. The host counts as
	///     a player like everyone else.
	/// </summary>
	private bool IsQuotaReached()
	{
		return Ctx.QuotaNeed > 0 && Ctx.LevelMedalists >= Ctx.QuotaNeed;
	}

	/// <summary>Whether the quota already sends the lobby on, which leaves nothing to snipe.</summary>
	private bool MovesOnByQuota()
	{
		return Ctx.Settings.HasQuota && IsQuotaReached();
	}

	/// <summary>How long everyone whose times count has been on the attempt they are driving.</summary>
	private List<float> RunTimes()
	{
		return ZeepkistNetwork.PlayerList.Where(player => Ctx.Counts(player.SteamID))
			.Select(Community.Services.Finishes.RunTimeOf)
			.OfType<float>()
			.ToList();
	}

	private bool ShouldAdvance()
	{
		return Ctx.Settings.Advance switch
		{
			LevelAdvance.SnipeWindow => Ctx.SnipeRemaining <= TimeSpan.Zero,
			LevelAdvance.FixedTimer => Ctx.LevelRemaining <= TimeSpan.Zero,
			LevelAdvance.Quota => Ctx.LevelTimeUp || IsQuotaReached(),
			LevelAdvance.SnipeOrQuota => Ctx.SnipeRemaining <= TimeSpan.Zero || IsQuotaReached(),
			_ => false,
		};
	}
}
