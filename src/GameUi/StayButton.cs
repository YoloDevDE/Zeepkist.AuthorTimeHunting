using System;
using AuthorTimeHunting.Enums;
using AuthorTimeHunting.Service;
using AuthorTimeHunting.States.Ath.StateMachine;
using AuthorTimeHunting.States.Ath.States;
using AuthorTimeHunting.Util;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     "Grind This Level" in the game's race results, left of Retry: after an author time with Autoskip on respawn, it
///     keeps the level to drive on. Retry is called "Next Level" then, in the author color, and keeps the focus,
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

	/// <summary>Retry's own colors, for when it is Retry again.</summary>
	private ButtonColors _retryColors;

	/// <summary>What the game called Retry before it became "Next Level", to give the word back.</summary>
	private string _retryText;

	public AthController ActiveRun { get; set; }

	/// <summary>Whether the game's race results are open.</summary>
	public bool ShowsResults => _results != null && _results.IsOpen;

	/// <summary>Takes the button out of the results window, when ATH is turned off.</summary>
	public void Dispose()
	{
		if (_copy != null)
		{
			Show(false);
			Object.Destroy(_copy);
		}

		SelectedMark.Remove(_results);
		_copy = null;
		_hint = null;
		_results = null;
		_retry = null;
	}

	/// <summary>Adds the button the first time this window opens, then shows it only when staying is a choice.</summary>
	public void OnOpen(RaceResultsUI results, GenericButton retry, GenericButton quit)
	{
		try
		{
			Add(results, retry, quit);
			Refresh();

			// The copy can come with Retry's selection, and keeps its own when Grind closed the window.
			_copy.GetComponentInChildren<GenericButton>(true).isSelected = false;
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

		Show(Stayable() != null && !UiSwitch.Hidden);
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

	private static string Name(GenericButton button)
	{
		return button == null ? "nothing" : button.name;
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

	private void Add(RaceResultsUI results, GenericButton retry, GenericButton quit)
	{
		if (_results == results)
		{
			return;
		}

		Dispose();
		_results = results;
		_retry = retry;
		_retryColors = new ButtonColors(retry);

		Transform slot = Slot(retry.transform);

		_copy = Object.Instantiate(slot.gameObject, slot.parent);
		_copy.name = _label;
		_copy.transform.SetSiblingIndex(slot.GetSiblingIndex());

		Transform hint = slot.parent.Find(_hintName);

		_hint = hint == null ? null : hint.gameObject;

		MoveLeft((RectTransform)_copy.transform, (RectTransform)slot, (RectTransform)Slot(quit.transform));

		GenericButton button = _copy.GetComponentInChildren<GenericButton>(true);

		GameButtons.Label(button, _label);
		GameButtons.Paint(button, Color.HudStyle.Action.Skip);
		button.disabled = false;
		button.onClick = new UnityEvent();
		button.onClick.AddListener(Stay);

		Link(retry, button, quit);
		SelectedMark.Add(button);
		SelectedMark.Add(retry);
		SelectedMark.Add(quit);
		Logger.LogDebug(
			$"StayButton: Retry leads right to '{Name(retry.right)}' and down to '{Name(retry.down)}'; " +
			$"the button sits at {_copy.transform.GetSiblingIndex()} in '{slot.parent.name}'."
		);
	}

	/// <summary>Retry is "Next Level" while staying is the other choice, and the game's own word otherwise.</summary>
	private void NameRetry(bool stayable)
	{
		foreach (TMP_Text label in _retry.GetComponentsInChildren<TMP_Text>(true))
		{
			Rename(label, stayable);
		}
	}

	private void PaintRetry(bool stayable)
	{
		if (!stayable)
		{
			_retryColors.Apply(_retry);
			return;
		}

		GameButtons.Paint(_retry, Color.HudZeepkist.Medal.Author);
	}

	/// <summary>The game's localizer would write its own word back over "Next Level", so it rests meanwhile.</summary>
	private void Rename(TMP_Text label, bool stayable)
	{
		Localize localize = label.GetComponent<Localize>();

		if (localize != null)
		{
			localize.enabled = !stayable;
		}

		if (label.text != _nextLabel)
		{
			_retryText = label.text;
		}

		label.text = stayable ? _nextLabel : _retryText;
	}

	private void Show(bool stayable)
	{
		_copy.SetActive(stayable);
		NameRetry(stayable);
		PaintRetry(stayable);

		if (_hint != null)
		{
			_hint.SetActive(!stayable);
		}
	}

	/// <summary>Stays, then retries: the respawn that follows keeps the level.</summary>
	private void Stay()
	{
		Stayable()?.Stay();
		_results.OnRetry();
	}

	/// <summary>The level the run is on, if the player may still choose to stay on it.</summary>
	private StateAthAuthorTaken Stayable()
	{
		if (ActiveRun == null || ActiveRun.Ctx.Overtime ||
		    ActiveRun.Ctx.Settings.AutoskipFor(Plugin.Instance.MyConfig.Autoskip.Value) != AutoskipMode.OnRespawn)
		{
			return null;
		}

		StateAthAuthorTaken taken = ActiveRun.CurrentLeafState as StateAthAuthorTaken;

		if (taken == null || taken.Staying || taken.MovingOn)
		{
			return null;
		}

		return taken;
	}
}
