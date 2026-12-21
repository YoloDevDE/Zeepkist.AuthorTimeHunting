using System;
using System.Collections.Generic;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.Service;
using ZeepkistClient;
using ZeepSDK.Level;

namespace AuthorTimeHunting.States.Community.States;

/// <summary>
///     The lobby races a level. Every new time under the target is a medal; the level advance the host picked
///     decides when the next level comes, and the clock running out ends the hunt.
/// </summary>
public class StateCommunityRacing(CommunityController controller) : CommunityState(controller)
{
	private CommunityCtx Ctx => Community.Ctx;

	public override void Enter()
	{
		LevelScriptableObject level = LevelApi.CurrentLevel;

		Ctx.StartLevel(level, Community.RandomLevels.Drawn(level.UID));
		Community.Broadcast.LevelStarted();
	}

	public override void Exit()
	{
		Ctx.FollowRace(false);
	}

	public override void Update()
	{
		Ctx.FollowRace(GameStateObserver.IsRacing && !Ctx.Paused);

		if (Ctx.IsTimeOver)
		{
			Controller.TransitionTo(new StateCommunityOver(Community));
			return;
		}

		if (ShouldAdvance())
		{
			Controller.TransitionTo(new StateCommunityNextLevel(Community));
			return;
		}

		Community.Broadcast.Refresh();
	}

	public override void OnLeaderboardUpdated()
	{
		List<CommunityScore> taken = Ctx.TakeMedals();

		foreach (CommunityScore score in taken)
		{
			bool opensSnipe = Ctx.Settings.Advance == LevelAdvance.SnipeWindow && Ctx.SnipeEndsAt == null;

			if (opensSnipe)
			{
				Ctx.SnipeEndsAt = Ctx.Played + TimeSpan.FromSeconds(Ctx.Settings.SnipeSeconds);
			}

			Community.Broadcast.MedalTaken(score, opensSnipe);
		}
	}

	private bool ShouldAdvance()
	{
		return Ctx.Settings.Advance switch
		{
			LevelAdvance.SnipeWindow => Ctx.SnipeRemaining <= TimeSpan.Zero,
			LevelAdvance.FixedTimer => Ctx.LevelRemaining <= TimeSpan.Zero,
			_ => Ctx.LevelRemaining <= TimeSpan.Zero || IsQuotaReached()
		};
	}

	/// <summary>Whether enough of the lobby has the medal. The host counts as a player like everyone else.</summary>
	private bool IsQuotaReached()
	{
		int players = ZeepkistNetwork.PlayerList.Count;

		return players > 0 && Ctx.LevelMedalists * 100 >= Ctx.Settings.QuotaPercent * players;
	}
}
