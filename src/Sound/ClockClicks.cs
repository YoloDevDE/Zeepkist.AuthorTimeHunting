namespace AuthorTimeHunting.Sound;

/// <summary>Clicks like a stopwatch when a hunt's clock starts, pauses or stops.</summary>
public class ClockClicks(HudSounds sounds)
{
	private bool _paused;

	private bool _running;

	/// <summary>Called every frame with what the clock does now.</summary>
	public void Tick(bool running, bool paused)
	{
		bool starts = running && !_running;
		bool stops = !running && _running;
		bool pauses = paused && !_paused;

		_running = running;
		_paused = paused;

		if (pauses)
		{
			sounds.ClockPause();
			return;
		}

		if (starts)
		{
			sounds.ClockStart();
			return;
		}

		if (!stops)
		{
			return;
		}

		sounds.ClockStop();
	}
}
