using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AuthorTimeHunting.Duel;
using AuthorTimeHunting.Gamemodes;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.Util;
using ZeepkistClient;
using ZeepkistNetworking;

namespace AuthorTimeHunting.Cards;

/// <summary>
///     Deals three cards after every three levels: good ones when most of them were taken, else bad ones. The next level is
///     on the playlist by then, so a card that changes which levels come up swaps it for another one. A duel deals after
///     every level, and as its players hunt the same levels, the next one stays.
/// </summary>
public class CardDealer(AthController ath)
{
	/// <summary>Waits for the player's pick and plays it. Nothing happens in a hunt without cards.</summary>
	public async Task DealAsync()
	{
		bool? good = Outcome(ath.Ctx);

		if (good == null)
		{
			return;
		}

		if (ath.Ctx.Settings.Duel)
		{
			await DealAsync(good.Value, good.Value ? "LEVEL TAKEN" : "LEVEL LOST");
			return;
		}

		int? taken = ath.Ctx.Cards.Collect(good.Value);

		if (taken == null)
		{
			Logger.LogInfo($"CardDealer: {ath.Ctx.Cards.Collected.Count} of {CardEffects.LevelsPerDeal} levels collected.");
			return;
		}

		await DealAsync(taken.Value * 2 > CardEffects.LevelsPerDeal, $"{taken} OF {CardEffects.LevelsPerDeal} LEVELS TAKEN");
	}

	/// <summary>Good cards or bad ones, under a <paramref name="title" /> that says what for.</summary>
	public async Task DealAsync(bool good, string title)
	{
		AthCtx ctx = ath.Ctx;
		int next = ctx.LevelNumber + 1;
		List<HuntCard> dealt = Deal(good, next);

		if (dealt.Count == 0)
		{
			Logger.LogInfo("CardDealer: No card fits the rules, none is dealt.");
			return;
		}

		Logger.LogInfo($"CardDealer: Dealing {string.Join(", ", dealt.Select(card => card.Name))}.");
		bool throws = ctx.Settings.Duel && good;
		HuntCard picked = await ath.Services.CardPick.PickAsync(good, title, Question(good), dealt, ctx.Cards, next);

		if (picked == null || !ath.IsTimerRunning)
		{
			return;
		}

		ctx.Cards.NotePick(picked, ctx.LevelNumber);

		if (throws)
		{
			ath.Services.Duel.Throw(picked);
			return;
		}

		await PlayAsync(picked, next);
	}

	private List<HuntCard> Deal(bool good, int next)
	{
		AthCtx ctx = ath.Ctx;

		if (ctx.Settings.Duel)
		{
			return DuelCards.Deal(good, ctx, ath.Services.Duel.Rivals);
		}

		return HuntCards.Deal(good, ctx.NextRules, ctx.Cards, next);
	}

	/// <summary>In a duel a level taken is a card for the opponent, and a level lost one to catch up with.</summary>
	private string Question(bool good)
	{
		if (ath.Ctx.Settings.Duel)
		{
			return good ? "Pick a card to throw at your opponent" : "You are behind - pick a card to help you";
		}

		return good ? "Pick a card to help you" : "Pick the card that hurts least";
	}

	/// <summary>
	///     Whether the level was taken, or lost at a price. Null for a level that deals no cards: a broken one, one left by
	///     a skip that is free, and the hunt's last.
	/// </summary>
	private bool? Outcome(AthCtx ctx)
	{
		if (!ctx.Settings.DealsCards || ctx.CurrentLevel.LevelBroken || ctx.HasReachedEnd || ctx.Overtime)
		{
			return null;
		}

		if (ctx.CurrentLevel.TargetAcquired)
		{
			return true;
		}

		SkipKind skip = ath.Hud().NextSkipKind;
		bool costless = skip == SkipKind.FreeSkip && !ctx.Settings.SkipsCost;

		return costless || skip is SkipKind.Life or SkipKind.Penalty ? false : null;
	}

	private async Task PlayAsync(HuntCard card, int next)
	{
		AthCtx ctx = ath.Ctx;
		RunSettings before = ctx.NextRules;

		ctx.Cards.Play(card, next);
		Logger.LogInfo($"CardDealer: '{card.Name}' is in play from level {next} on.");

		if (!ctx.DrawsLevels || ctx.Settings.Duel || ctx.NextRules.DrawsLike(before))
		{
			return;
		}

		await SwapNextLevelAsync();
	}

	/// <summary>Draws another next level under the new rules. When that fails, the one drawn before stays.</summary>
	private async Task SwapNextLevelAsync()
	{
		ZeepkistLobby lobby = ZeepkistNetwork.CurrentLobby;
		int index = lobby.CurrentPlaylistIndex + 1;

		if (index >= lobby.Playlist.Count)
		{
			Logger.LogWarning("CardDealer: No next level on the playlist to swap.");
			return;
		}

		OnlineZeeplevel old = lobby.Playlist[index];

		try
		{
			OnlineZeeplevel level = await ath.DrawNextLevelAsync();
			await ath.Services.WorkshopDownloads.WaitUntilReadyAsync(level);

			if (!ath.Services.CardPick.Visible)
			{
				Logger.LogInfo("CardDealer: The level ended meanwhile, the next one stays.");
				return;
			}

			ath.RandomLevels.Reject(old.UID);
			await ath.Services.Playlist.ReplaceLevelInCurrentPlaylist(old, level);
		}
		catch (Exception e)
		{
			Logger.LogError($"CardDealer: Could not swap '{old.Name}', the next level: {e.Message}");
		}
	}
}
