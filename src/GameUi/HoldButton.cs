using System;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Rewired;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Player = Rewired.Player;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     Makes a button of the game's pause menu act only once held for <see cref="UiHold.Seconds" />, with the mouse or
///     the controller's accept, a fill running along it meanwhile. A shorter click says to hold it.
/// </summary>
public class HoldButton : MonoBehaviour
{
	/// <summary>How much of the white fill shows over the button.</summary>
	private const float _fillAlpha = 0.3f;

	private GenericButton _button;

	/// <summary>What the button does once it was held long enough.</summary>
	private Action _done;

	private RectTransform _fill;

	/// <summary>Whether this press already acted, so it acts once and the click on letting go says nothing.</summary>
	private bool _fired;

	private string _hint;

	/// <summary>When the current press started, or below 0 while nothing presses it.</summary>
	private float _since = -1f;

	private void Update()
	{
		if (!Held())
		{
			_since = -1f;
			_fill.anchorMax = new Vector2(0f, 1f);
			return;
		}

		Press();

		if (_fired)
		{
			return;
		}

		float progress = Mathf.Clamp01((Time.unscaledTime - _since) / UiHold.Seconds);

		_fill.anchorMax = new Vector2(progress, 1f);

		if (progress < 1f)
		{
			return;
		}

		_fired = true;
		_done();
	}

	/// <summary>Puts the hold on <paramref name="button" />: its click only says to hold, the hold does <paramref name="done" />.</summary>
	public static void Add(GenericButton button, string hint, Action done)
	{
		HoldButton hold = button.gameObject.AddComponent<HoldButton>();

		hold._button = button;
		hold._hint = hint;
		hold._done = done;
		hold._fill = Fill(button);
		button.onClick = new UnityEvent();
		button.onClick.AddListener(hold.Clicked);
	}

	/// <summary>A new press starts the count from now.</summary>
	private void Press()
	{
		if (_since >= 0f)
		{
			return;
		}

		_since = Time.unscaledTime;
		_fired = false;
	}

	/// <summary>The game clicks on letting go of the mouse and on pressing accept; neither acts, a short one says to hold.</summary>
	private void Clicked()
	{
		if (_fired || Held())
		{
			return;
		}

		FrogNotification.Warn(_hint);
	}

	private bool Held()
	{
		if (_button == null || _button.disabled)
		{
			return false;
		}

		return (_button.isHover && Input.GetMouseButton(0)) || (_button.isSelected && AcceptHeld());
	}

	private static bool AcceptHeld()
	{
		if (!ReInput.isReady)
		{
			return false;
		}

		Player player = ReInput.players.GetPlayer(RewiredConsts.Player.Singleplayer);

		return player.GetButton(RewiredConsts.Action.Menu_MenuAccept);
	}

	/// <summary>A white bar over the button's face, from the left edge, as wide as the hold has come.</summary>
	private static RectTransform Fill(GenericButton button)
	{
		GameObject bar = new("ATH Hold", typeof(RectTransform), typeof(Image));
		RectTransform rect = bar.GetComponent<RectTransform>();
		Image image = bar.GetComponent<Image>();

		rect.SetParent(button.buttonImage.transform, false);
		rect.SetAsFirstSibling();
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = new Vector2(0f, 1f);
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		image.color = new Color(1f, 1f, 1f, _fillAlpha);
		image.raycastTarget = false;

		return rect;
	}
}
