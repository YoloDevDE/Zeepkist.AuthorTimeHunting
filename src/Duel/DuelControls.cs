using System;
using System.Collections.Generic;
using System.Linq;
using AuthorTimeHunting.Commands;
using AuthorTimeHunting.Entities;
using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.Util;
using UnityEngine;

namespace AuthorTimeHunting.Duel;

/// <summary>
///     Pause, restart, end and broken level in a duel. The player asks for one, and it only happens once the opponent
///     agrees. The breaks of a duel share a small budget.
/// </summary>
public class DuelControls(DuelService duel, ModServices services)
{
	private const float _askSeconds = 30f;

	/// <summary>Shorter than the question stands for who asked, so a late yes never comes to nothing.</summary>
	private const float _answerSeconds = 25f;

	private const float _pauseSeconds = 120f;

	private const float _noteSeconds = 6f;

	/// <summary>What the player may do right now without asking, as it was agreed on.</summary>
	private DuelAsk? _allowed;

	/// <summary>Whether the break has reached the player's own hunt. It waits for a level and never cuts a last attempt.</summary>
	private bool _held;

	private float _pauseLeft = _pauseSeconds;

	private float _tickedAt;

	/// <summary>The question that waits for an answer, or null.</summary>
	public DuelVote Vote { get; private set; }

	/// <summary>Whether both hunts are on a break.</summary>
	public bool IsPausing { get; private set; }

	public int PauseLeft => Mathf.Max(0, Mathf.CeilToInt(_pauseLeft));

	/// <summary>How many seconds are left for the answer.</summary>
	public int VoteLeft => Vote == null ? 0 : Mathf.Max(0, Mathf.CeilToInt(Vote.Until - Time.unscaledTime));

	public void Reset()
	{
		Vote = null;
		IsPausing = false;
		_held = false;
		_pauseLeft = _pauseSeconds;
	}

	/// <summary>What is asked for, as the words after "asks": "for a pause".</summary>
	public static string Words(DuelAsk ask)
	{
		return ask switch
		{
			DuelAsk.Pause => "for a pause",
			DuelAsk.Restart => "to restart the duel on new levels",
			DuelAsk.End => "to end the duel as it stands",
			_ => "to skip their level as broken for you both"
		};
	}

	/// <summary>Asks the opponent when they have a say in it. False when the player may just do it.</summary>
	public bool MustAsk(DuelAsk ask)
	{
		if (!HasSay(ask))
		{
			return false;
		}

		Ask(ask);

		return true;
	}

	/// <summary>Leaves the duel without asking anyone: the opponent wins.</summary>
	public void GiveUp()
	{
		Vote = null;
		Allow(DuelAsk.End, AthRequests.Stop);
	}

	/// <summary>The player no longer wants what they asked for.</summary>
	public void TakeBack()
	{
		if (Vote == null || !Vote.Own)
		{
			return;
		}

		duel.Send(new DuelMessage { Kind = DuelMessageKind.Answer, Ask = Vote.Ask });
		Vote = null;
	}

	public void Answer(bool agrees)
	{
		DuelVote vote = Vote;

		if (vote == null || vote.Own)
		{
			return;
		}

		Vote = null;
		duel.Send(new DuelMessage { Kind = DuelMessageKind.Answer, Ask = vote.Ask, Agrees = agrees });

		if (!agrees)
		{
			return;
		}

		Carry(vote);
	}

	/// <summary>
	///     The opponent asks. Two questions that cross are a yes to each other when they are the same - but for a restart,
	///     which comes with levels - and a no when they are not.
	/// </summary>
	public void OnAsked(DuelRival rival, DuelMessage question)
	{
		DuelAsk ask = question.Ask;
		List<LevelItem> levels = question.Levels;
		DuelVote own = Vote?.Own == true ? Vote : null;

		if (own != null && own.Ask == ask && ask != DuelAsk.Restart)
		{
			Vote = null;
			Carry(own);
			Share(question.LevelUid);
			return;
		}

		if (own != null || !duel.IsOnScreen || (ask == DuelAsk.Restart && (levels == null || levels.Count == 0)))
		{
			duel.Send(new DuelMessage { Kind = DuelMessageKind.Answer, Ask = ask });
			return;
		}

		Vote = new DuelVote(ask, false)
		{
			Until = Time.unscaledTime + _answerSeconds, Levels = levels, LevelUid = question.LevelUid
		};
		services.Sounds.Question();
		FrogNotification.Warn($"{rival.Name} asks {Words(ask)}. /ath duel accept says yes", _noteSeconds);
	}

	/// <summary>The opponent answers, or takes their own question back.</summary>
	public void OnAnswered(DuelRival rival, DuelAsk ask, bool agrees)
	{
		DuelVote vote = Vote;

		if (vote == null || vote.Ask != ask)
		{
			return;
		}

		Vote = null;

		if (!vote.Own)
		{
			FrogNotification.Info($"{rival.Name} took the question back", _noteSeconds);
			return;
		}

		if (!agrees)
		{
			FrogNotification.Warn($"{rival.Name} said no", _noteSeconds);
			return;
		}

		FrogNotification.Success($"{rival.Name} agreed", _noteSeconds);
		Carry(vote);
	}

	/// <summary>The opponent goes on, so the player does too.</summary>
	public void OnResumed()
	{
		if (!IsPausing)
		{
			return;
		}

		EndPause();
	}

	public void Tick()
	{
		float passed = Time.unscaledTime - _tickedAt;

		_tickedAt = Time.unscaledTime;

		if (Vote != null && Time.unscaledTime >= Vote.Until)
		{
			FrogNotification.Info(Vote.Own ? "No answer to your question" : "The question has lapsed", _noteSeconds);
			Vote = null;
		}

		if (!IsPausing)
		{
			return;
		}

		_pauseLeft -= passed;
		TickPause();
	}

	/// <summary>An opponent who is done has no say in the player's hunt, only in a new one.</summary>
	private bool HasSay(DuelAsk ask)
	{
		return duel.IsRacing && _allowed != ask
		                     && duel.Rivals.Any(rival => !rival.Gone && (!rival.Score.Over || ask == DuelAsk.Restart));
	}

	private void Ask(DuelAsk ask)
	{
		if (Vote?.Own == false && Vote.Ask == ask)
		{
			Answer(true);
			return;
		}

		if (Vote != null)
		{
			FrogNotification.Warn("One question is still open", _noteSeconds);
			return;
		}

		if (ask == DuelAsk.Pause && (IsPausing || PauseLeft == 0))
		{
			FrogNotification.Warn("This duel has no pause left", _noteSeconds);
			return;
		}

		Vote = new DuelVote(ask, true) { Until = Time.unscaledTime + _askSeconds, AskedOn = duel.Run.Ctx.CurrentLevel };

		if (ask == DuelAsk.Restart)
		{
			AskRestart(Vote);
			return;
		}

		duel.Send(new DuelMessage
		{
			Kind = DuelMessageKind.Ask, Ask = ask, LevelUid = ask == DuelAsk.Broken ? Vote.AskedOn?.LevelUid : null
		});
	}

	/// <summary>The new levels go out with the question, so both can start as soon as it is answered.</summary>
	private async void AskRestart(DuelVote vote)
	{
		vote.Levels = await duel.DrawAsync();

		if (Vote != vote)
		{
			return;
		}

		if (vote.Levels.Count == 0)
		{
			Vote = null;
			FrogNotification.Error("Could not get levels for a new duel, try again in a moment", _noteSeconds);
			return;
		}

		vote.Until = Time.unscaledTime + _askSeconds;
		duel.Send(new DuelMessage { Kind = DuelMessageKind.Ask, Ask = DuelAsk.Restart, Levels = vote.Levels });
	}

	/// <summary>Does what both agreed on.</summary>
	private void Carry(DuelVote vote)
	{
		switch (vote.Ask)
		{
			case DuelAsk.Pause:
				IsPausing = true;
				_held = false;
				break;
			case DuelAsk.Restart:
				duel.Restart(vote.Levels);
				break;
			case DuelAsk.End:
				duel.Run?.EndEarly();
				break;
			case DuelAsk.Broken when vote.Own:
				WriteOff(vote);
				break;
			case DuelAsk.Broken:
				Share(vote.LevelUid);
				break;
		}
	}

	/// <summary>
	///     The level is broken for the player too: skipped right away when they are on it without its target, else once they
	///     get to it.
	/// </summary>
	private void Share(string levelUid)
	{
		Level level = duel.Run?.Ctx.CurrentLevel;

		if (levelUid == null)
		{
			return;
		}

		duel.ShareBroken(levelUid);

		if (level?.LevelUid != levelUid || level.TargetAcquired || level.LevelBroken || !GameStateObserver.IsRacing)
		{
			return;
		}

		Allow(DuelAsk.Broken, AthRequests.SkipBroken);
	}

	private void WriteOff(DuelVote vote)
	{
		if (duel.Run?.Ctx.CurrentLevel != vote.AskedOn)
		{
			return;
		}

		Allow(DuelAsk.Broken, AthRequests.SkipBroken);
	}

	private void Allow(DuelAsk ask, Action action)
	{
		_allowed = ask;

		try
		{
			action();
		}
		finally
		{
			_allowed = null;
		}
	}

	/// <summary>The break ends for both when one of them goes on, or when it is used up.</summary>
	private void TickPause()
	{
		if (PauseLeft == 0 || !duel.IsRacing || (_held && !duel.Run.Ctx.IsPaused))
		{
			duel.Send(new DuelMessage { Kind = DuelMessageKind.Resume });
			EndPause();
			return;
		}

		if (_held || !CanHold())
		{
			return;
		}

		duel.Run.PauseRun();
		_held = duel.Run.Ctx.IsPaused;
	}

	private bool CanHold()
	{
		return !services.CardPick.Visible && !duel.Run.IsDrivingLastAttempt && ControlPanel.CanPause(duel.Run.Hud());
	}

	private void EndPause()
	{
		IsPausing = false;
		_held = false;
		duel.Run?.ResumeRun();
		FrogNotification.Info($"The duel goes on. {PauseLeft}s of pause left", _noteSeconds);
	}
}
