namespace AuthorTimeHunting.States.Ath.StateMachine;

/// <summary>
///     The sub-machine of one phase of a run. It walks its waits and finishes; the parent state
///     decides where the run goes, reading <see cref="HasFailed" /> when the phase could not go on.
/// </summary>
public abstract class AthPhaseController : StateMachineBase
{
	protected AthPhaseController(AthController ath)
	{
		Ath = ath;
	}

	public AthController Ath { get; }

	public bool HasFailed { get; private set; }

	/// <summary>The run came to its natural end: the clock is up, or a fixed playlist has nothing left.</summary>
	public bool HasRunOut { get; private set; }

	/// <summary>The run ended with the car still on the track, so the recap waits for the respawn.</summary>
	public bool HoldsRecap { get; private set; }

	/// <summary>
	///     Ends the phase on the note that it could not go on. Failing and finishing are one call,
	///     so the flag can never be raised without the run moving on.
	/// </summary>
	public void Fail()
	{
		HasFailed = true;
		InvokeFinish();
	}

	/// <summary>Ends the phase on the note that the run is over, not broken.</summary>
	public void RunOut()
	{
		HasRunOut = true;
		InvokeFinish();
	}

	/// <summary>Ends the run before the respawn: over, but the recap only comes with the respawn.</summary>
	public void RunOutUntilRespawn()
	{
		HoldsRecap = true;
		RunOut();
	}
}
