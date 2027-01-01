using AuthorTimeHunting.Service;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     A thin, round ring in a soft white around one of the game's buttons while the controller is on it, with a faint glow.
///     The game only changes the button's color, which says nothing between buttons of different colors, and blinks its words
///     away in the race results, which stay here.
/// </summary>
public class SelectedMark : MonoBehaviour
{
	private const string _ringName = "ATH Selected";

	/// <summary>How far the ring's picture reaches past the button, and how big its corners are, as shares of the height.</summary>
	private const float _outwardShare = 0.15f;

	private const float _cornerShare = 0.32f;

	private GenericButton _button;

	private TMP_Text[] _labels;

	private Image _ring;

	/// <summary>After the game has blinked the words.</summary>
	private void LateUpdate()
	{
		bool shown = _button.isSelected && !UiSwitch.Hidden;

		_ring.enabled = shown;

		if (!shown)
		{
			return;
		}

		Fit();

		foreach (TMP_Text label in _labels)
		{
			label.alpha = 1f;
		}
	}

	/// <summary>Marks the button from now on, once however often it is asked for.</summary>
	public static void Add(GenericButton button)
	{
		if (button == null || button.GetComponent<SelectedMark>() != null)
		{
			return;
		}

		SelectedMark mark = button.gameObject.AddComponent<SelectedMark>();

		mark._button = button;
		mark._labels = button.GetComponentsInChildren<TMP_Text>(true);
		mark._ring = Ring(button.transform);
	}

	/// <summary>Takes the marks off every button under <paramref name="root" />.</summary>
	public static void Remove(Component root)
	{
		if (root == null)
		{
			return;
		}

		foreach (SelectedMark mark in root.GetComponentsInChildren<SelectedMark>(true))
		{
			Destroy(mark._ring.gameObject);
			Destroy(mark);
		}
	}

	private static Image Ring(Transform button)
	{
		Image ring = new GameObject(_ringName, typeof(RectTransform)).AddComponent<Image>();

		ring.rectTransform.SetParent(button, false);
		ring.rectTransform.anchorMin = Vector2.zero;
		ring.rectTransform.anchorMax = Vector2.one;
		ring.sprite = RingSprite.Get();
		ring.type = Image.Type.Sliced;
		ring.fillCenter = false;
		ring.raycastTarget = false;
		ring.enabled = false;

		return ring;
	}

	/// <summary>The button may have been laid out anew since.</summary>
	private void Fit()
	{
		float height = ((RectTransform)_button.transform).rect.height;
		Vector2 outward = Vector2.one * (height * _outwardShare);

		_ring.rectTransform.offsetMin = -outward;
		_ring.rectTransform.offsetMax = outward;
		_ring.pixelsPerUnitMultiplier = RingSprite.Border / (height * _cornerShare);
	}
}
