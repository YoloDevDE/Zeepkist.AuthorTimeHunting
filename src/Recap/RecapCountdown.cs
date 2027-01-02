using AuthorTimeHunting.RunBar;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath;
using UnityEngine;
using Logger = AuthorTimeHunting.Util.Logger;

namespace AuthorTimeHunting.Recap;

/// <summary>
///     Brings up the recap of a hunt that is over without cutting off an attempt: it waits while the driver still moves, in
///     the zeepkist or thrown out of it, and counts down once they are through the finish or lie still.
/// </summary>
public class RecapCountdown
{
	private const float _seconds = 5f;

	/// <summary>How long the driver has to be slower than this, in km/h, before they count as lying still.</summary>
	private const float _stillSeconds = 2f;

	private const float _stillKmh = 1f;

	private readonly AthCtx _ctx;

	/// <summary>When the recap comes up, or null while it waits.</summary>
	private float? _dueAt;

	private float _movedAt = Time.unscaledTime;

	public RecapCountdown(AthCtx ctx)
	{
		_ctx = ctx;
		_ctx.AwaitsRecap = true;
	}

	/// <summary>The recap is up, or nobody waits for it any more.</summary>
	public void End()
	{
		_ctx.AwaitsRecap = false;
		_ctx.RecapIn = null;
	}

	/// <summary>Called every frame once the hunt is over. Returns whether the recap is due: at once without an attempt on the track.</summary>
	public bool Tick()
	{
		if (!GameStateObserver.IsDrivingAttempt)
		{
			return true;
		}

		if (GameStateObserver.IsGamePaused || !IsAtRest())
		{
			_dueAt = null;
			_ctx.RecapIn = null;
			return false;
		}

		if (_dueAt == null)
		{
			_dueAt = Time.unscaledTime + _seconds;
			RunMessage.RecapComing((int)_seconds);
			Logger.LogInfo("RecapCountdown: The attempt is through, the recap counts down.");
		}

		float left = _dueAt.Value - Time.unscaledTime;
		_ctx.RecapIn = Mathf.Max(1, Mathf.CeilToInt(left));

		return left <= 0f;
	}

	private bool IsAtRest()
	{
		if (GameStateObserver.HasFinished)
		{
			return true;
		}

		if (GameStateObserver.DriverSpeedKmh > _stillKmh)
		{
			_movedAt = Time.unscaledTime;
		}

		return Time.unscaledTime - _movedAt >= _stillSeconds;
	}
}
