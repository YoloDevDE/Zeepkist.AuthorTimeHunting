using System.Linq;
using Rewired;
using RewiredConsts;
using UnityEngine;
using Player = Rewired.Player;

namespace AuthorTimeHunting.States.Ath;

/// <summary>
///     How long the respawn button has been held: the frame the hold opens the ATH Quick Menu, the frame it is let
///     go again, and a tap that never got that far.
/// </summary>
public class RespawnHold
{
	public const float HoldSeconds = 0.6f;

	/// <summary>How long a let-go may last and still count as held - the respawn wipe drops the button for a moment.</summary>
	private const float _graceSeconds = 0.25f;

	private bool _fired;

	private float _held;

	/// <summary>The press began while the game was taking gameplay input, so it was a respawn and not a menu press.</summary>
	private bool _pressing;

	private float _releasedFor;

	/// <summary>How far the hold has come, 0 to 1. Back to 0 once it has fired.</summary>
	public float Progress => _fired ? 0f : Mathf.Clamp01(_held / HoldSeconds);

	/// <summary>True on the one frame a press is known to have been a tap: let go before the hold was full.</summary>
	public bool Tapped { get; private set; }

	/// <summary>True on the one frame a full hold is let go.</summary>
	public bool LetGo { get; private set; }

	/// <summary>Called once a frame. True on the one frame the hold reaches its full length.</summary>
	public bool Tick()
	{
		Tapped = false;
		LetGo = false;

		if (!IsPressed())
		{
			Release();

			return false;
		}

		_releasedFor = 0f;

		if (_fired)
		{
			return false;
		}

		_held += Time.unscaledDeltaTime;
		_fired = _held >= HoldSeconds;

		return _fired;
	}

	/// <summary>
	///     A full hold ends the moment it is let go. A shorter one waits out the grace, then starts the next hold
	///     from nothing and counts as a tap.
	/// </summary>
	private void Release()
	{
		_releasedFor += Time.unscaledDeltaTime;

		if (!_fired && _releasedFor < _graceSeconds)
		{
			return;
		}

		LetGo = _fired;
		Tapped = _held > 0f && !_fired;
		_held = 0f;
		_fired = false;
		_pressing = false;
	}

	/// <summary>
	///     A press has to begin as a respawn, but is followed on the button itself: once the Quick Menu is up, the
	///     game's gameplay input is switched off and no longer reports it.
	/// </summary>
	private bool IsPressed()
	{
		if (!ReInput.isReady)
		{
			return false;
		}

		Player player = ReInput.players.GetPlayer(RewiredConsts.Player.Singleplayer);

		if (player.GetButtonDown(Action.Gameplay_Reset))
		{
			_pressing = true;
		}

		return _pressing && player.controllers.maps.ElementMapsWithAction(Action.Gameplay_Reset, false)
			.Any(IsHeld);
	}

	private static bool IsHeld(ActionElementMap map)
	{
		Controller controller = map.controllerMap?.controller;

		return controller != null && controller.GetButtonById(map.elementIdentifierId);
	}
}
