using System;
using System.Threading.Tasks;
using AuthorTimeHunting.Cards;
using AuthorTimeHunting.States.Ath.States;
using AuthorTimeHunting.Util;

namespace AuthorTimeHunting.States.Ath.StateMachine;

/// <summary>
///     Playing a level is the one phase with two good endings: the level was driven to its
///     author time and the run walks away with a medal, or it was given up on and the run
///     walks away with a skip. <see cref="WasSkipped" /> is which of the two happened.
/// </summary>
public class AthPlayingController : AthPhaseController
{
	public AthPlayingController(AthController ath)
		: base(ath)
	{
		InitialState = new StateAthWaitingForFirstRun(this);
		FinalState = new StateAthPhaseFinished(this);
	}

	public bool WasSkipped { get; private set; }

	/// <summary>The next level on its way into the playlist. A skip sent before it is in would land on an old level.</summary>
	public Task NextLevel { get; set; } = Task.CompletedTask;

	/// <summary>ATH asked for the next level: the run is leaving this one.</summary>
	public bool MovingOn { get; private set; }

	/// <summary>Whether the level is behind the run.</summary>
	public bool IsOver => CurrentState == FinalState;

	public override StateBase InitialState { get; }

	public override StateBase FinalState { get; }

	/// <summary>
	///     The player gives the level up, or is done with one already taken. Not before its round starts: only then is
	///     the next level on its way.
	/// </summary>
	public void LeaveLevel()
	{
		if (MovingOn || CurrentState is StateAthWaitingForFirstRun)
		{
			return;
		}

		Ath.ResumeRun();

		if (CurrentState is StateAthAuthorTaken)
		{
			MoveOn();
			return;
		}

		TransitionTo(new StateAthLevelLost(this));
	}

	/// <summary>
	///     Asks for the next level, once it is in the playlist and the hunt has dealt its cards. Asking twice would skip
	///     two levels.
	/// </summary>
	public async void MoveOn()
	{
		if (MovingOn)
		{
			return;
		}

		MovingOn = true;

		try
		{
			await NextLevel;

			if (IsOver)
			{
				return;
			}

			await new CardDealer(Ath).DealAsync();

			if (IsOver || !Ath.IsTimerRunning)
			{
				return;
			}

			await Ath.Services.Playlist.SkipLevel();
		}
		catch (Exception ex)
		{
			Logger.LogFatal($"AthPlayingController: Could not move on to the next level: {ex.Message}");
			FrogNotification.Error("The server did not take the playlist - the hunt was stopped");
			Fail();
		}
	}

	/// <summary>In overtime and after a lost duel there is no next level to skip to - leaving the level ends the run.</summary>
	public void Skip()
	{
		if (Ath.Ctx.OnFinalLevel)
		{
			RunOut();
			return;
		}

		WasSkipped = true;
		InvokeFinish();
	}
}
