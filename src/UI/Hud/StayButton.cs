using System;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.States.Ath.States;
using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>
///     "Grind This Level" in the game's race results, left of Retry and in the hunt's color: after an author time
///     with Quick Reset on, it keeps the level to drive on. Retry is called "Next Level" then and keeps the focus,
///     so respawn twice or respawn and A both play the next level.
/// </summary>
public class StayButton
{
	private const string _label = "Grind This Level";

	private const string _nextLabel = "Next Level";

	/// <summary>The game's "press respawn to continue" line, which sits where the button goes.</summary>
	private const string _hintName = "PressToContinue";

	private GameObject _copy;

	private GameObject _hint;

	/// <summary>The results window the button was added to. A new scene brings a new one.</summary>
	private RaceResultsUI _results;

	private GenericButton _retry;

	/// <summary>What the game called Retry before it became "Next Level", to give the word back.</summary>
	private string _retryText;

	public AthController ActiveRun { get; set; }

	/// <summary>Adds the button the first time this window opens, then shows it only when staying is a choice.</summary>
	public void OnOpen(RaceResultsUI results, GenericButton retry, GenericButton quit)
	{
		try
		{
			Add(results, retry, quit);
			Refresh();
		}
		catch (Exception e)
		{
			Logger.LogError($"StayButton: Could not show the button: {e.Message}\n{e.StackTrace}");
		}
	}

	/// <summary>
	///     Shows the button only when staying is a choice. The results can open a moment before the run knows the
	///     author time is taken, so the run asks again once it does.
	/// </summary>
	public void Refresh()
	{
		if (_copy == null || _retry == null)
		{
			return;
		}

		bool stayable = Stayable() != null;

		_copy.SetActive(stayable);
		NameRetry(_retry.buttonText, stayable);

		if (_hint != null)
		{
			_hint.SetActive(!stayable);
		}
	}

	/// <summary>Takes the button out of the results window, when ATH is turned off.</summary>
	public void Dispose()
	{
		if (_copy != null)
		{
			Object.Destroy(_copy);
		}

		if (_hint != null)
		{
			_hint.SetActive(true);
		}

		_copy = null;
		_hint = null;
		_results = null;
		_retry = null;
	}

	private void Add(RaceResultsUI results, GenericButton retry, GenericButton quit)
	{
		if (_results == results)
		{
			return;
		}

		Dispose();
		_results = results;
		_retry = retry;

		Transform slot = Slot(retry.transform);

		_copy = Object.Instantiate(slot.gameObject, slot.parent);
		_copy.name = _label;
		_copy.transform.SetSiblingIndex(slot.GetSiblingIndex());
		_hint = slot.parent.Find(_hintName)?.gameObject;

		MoveLeft((RectTransform)_copy.transform, (RectTransform)slot, (RectTransform)Slot(quit.transform));

		GenericButton button = _copy.GetComponentInChildren<GenericButton>(true);

		GameButtons.Label(button, _label);
		GameButtons.Icon(button, UiIcon.Play);
		GameButtons.Paint(button, Color.HudZeepkist.Medal.Author);
		button.disabled = false;
		button.onClick = new UnityEvent();
		button.onClick.AddListener(Stay);

		Link(retry, button, quit);
		Logger.LogInfo($"StayButton: Retry leads right to '{Name(retry.right)}' and down to '{Name(retry.down)}'; "
		               + $"the button sits at {_copy.transform.GetSiblingIndex()} in '{slot.parent.name}'.");
	}

	/// <summary>Retry is "Next Level" while staying is the other choice, and the game's own word otherwise.</summary>
	private void NameRetry(TMP_Text label, bool stayable)
	{
		if (label == null)
		{
			return;
		}

		if (label.text != _nextLabel)
		{
			_retryText = label.text;
		}

		label.text = stayable ? _nextLabel : _retryText;
	}

	/// <summary>The level the run is on, if the player may still choose to stay on it.</summary>
	private StateAthAuthorTaken Stayable()
	{
		if (ActiveRun == null || ActiveRun.Ctx.Overtime || !Plugin.Instance.MyConfig.QuickReset.Value)
		{
			return null;
		}

		StateAthAuthorTaken taken = ActiveRun.CurrentLeafState as StateAthAuthorTaken;

		if (taken == null || taken.Staying)
		{
			return null;
		}

		return taken;
	}

	/// <summary>Stays, then retries: the respawn that follows keeps the level.</summary>
	private void Stay()
	{
		Stayable()?.Stay();
		_results.OnRetry();
	}

	/// <summary>
	///     The game places its buttons by anchors, not by a layout group, so the copy would lie under Retry. It moves
	///     one slot left: as far from Retry as Retry is from Quit.
	/// </summary>
	private static void MoveLeft(RectTransform copy, RectTransform retry, RectTransform quit)
	{
		Vector2 step = new(quit.anchorMin.x - retry.anchorMin.x, 0f);

		copy.anchorMin = retry.anchorMin - step;
		copy.anchorMax = retry.anchorMax - step;
	}

	/// <summary>The holder the game hangs the button in by itself, or the button when it shares its parent.</summary>
	private static Transform Slot(Transform button)
	{
		Transform slot = button;

		while (slot.parent != null && slot.parent.childCount == 1)
		{
			slot = slot.parent;
		}

		return slot;
	}

	/// <summary>The new button, then Retry, then Quit - sideways if Retry led sideways to Quit, otherwise down.</summary>
	private static void Link(GenericButton retry, GenericButton stay, GenericButton quit)
	{
		if (retry.right == quit)
		{
			stay.right = retry;
			retry.left = stay;
			return;
		}

		stay.down = retry;
		retry.up = stay;
	}

	private static string Name(GenericButton button)
	{
		return button == null ? "nothing" : button.name;
	}
}
