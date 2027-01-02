using AuthorTimeHunting.Enums;
using AuthorTimeHunting.GameUi;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using UnityEngine;

namespace AuthorTimeHunting.States.Ath.States;

/// <summary>
///     The author time is beaten and the level is over. It stays drivable with the clock and the counters
///     stopped. Autoskip moves the hunt on, by itself or with the next respawn, unless the player chose to stay. The
///     hunt's last target ends it by itself.
///     Nothing is announced here - <see cref="FinishVerdict" /> already says it.
/// </summary>
public class StateAthAuthorTaken(AthPlayingController phase) : AthState(phase, phase.Ath)
{
	/// <summary>How long after the finish Autoskip moves on by itself, so the time and the medal are seen.</summary>
	private const float _successSeconds = 0.5f;

	/// <summary>How long after the finish the hunt ends with its last target, so the medal's sound is heard first.</summary>
	private const float _lastSeconds = 1.5f;

	/// <summary>When Autoskip moves on by itself. Set as the target is taken, so a setting changed later waits for a respawn.</summary>
	private float _skipAt = float.PositiveInfinity;

	/// <summary>A respawn only respawns: the player stays on this level, or the next one is already on its way.</summary>
	public bool Staying { get; private set; }

	/// <summary>Autoskip asked for the next level: the run is leaving this one, nothing on it is driven any more.</summary>
	public bool MovingOn => phase.MovingOn;

	private AutoskipMode Autoskip => AthController.Ctx.Settings.AutoskipFor(Plugin.Instance.MyConfig.Autoskip.Value);

	public override void Enter()
	{
		AthController.Ctx.CurrentLevel.Stop();
		AthController.Services.Stay.Refresh();

		if (IsLastLevel())
		{
			_skipAt = Time.unscaledTime + _lastSeconds;
			return;
		}

		if (Autoskip != AutoskipMode.OnSuccess)
		{
			return;
		}

		_skipAt = Time.unscaledTime + _successSeconds;
	}

	public override void OnCrossedFinishLine(float time)
	{
		if (!GameStateObserver.AllCheckpointsPassed)
		{
			return;
		}

		AthController.Ctx.CurrentLevel.CompareToFastest(time);
		AthController.Ctx.CurrentLevel.NoteLaterFinish();
	}

	/// <summary>On the run's last level a respawn ends the run. Otherwise, with Autoskip, it plays the next level.</summary>
	public override void OnPlayerSpawned()
	{
		if (IsLastLevel())
		{
			phase.RunOut();
			return;
		}

		if (Autoskip == AutoskipMode.Disabled)
		{
			return;
		}

		MoveOn();
	}

	/// <summary>
	///     An author time taken in overtime, or the one that brings in the targets or levels the hunt ends after, is
	///     the run's last: leaving the level ends the run. Any other is left for the next level with the target skip.
	/// </summary>
	public override void OnRoundEnded()
	{
		if (IsLastLevel())
		{
			phase.RunOut();
			return;
		}

		AthController.Services.Sounds.TargetSkip();
		Controller.InvokeFinish();
	}

	public override void OnRoundStarted()
	{
		AthController.Ctx.CurrentLevel.SealAttempt();
	}

	/// <summary>Keeps the level to drive on: from here a respawn only respawns.</summary>
	public void Stay()
	{
		Staying = true;
	}

	public override void Update()
	{
		AthController.Ctx.CurrentLevel.TrackDriving(GameStateObserver.CurrentDriving, Time.deltaTime);

		if (Time.unscaledTime < _skipAt)
		{
			return;
		}

		if (IsLastLevel())
		{
			phase.RunOut();
			return;
		}

		MoveOn();
	}

	private bool IsLastLevel()
	{
		return AthController.Ctx.Overtime || AthController.Ctx.HasReachedEnd;
	}

	private void MoveOn()
	{
		if (Staying)
		{
			return;
		}

		phase.MoveOn();
	}
}
