using AuthorTimeHunting.UI.Toolkit;
using I2.Loc;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.GameUi;

/// <summary>Turns a copy of one of the game's own buttons into an ATH one: its own label, icon and color.</summary>
public static class GameButtons
{
	private const string _iconName = "ATH Icon";

	/// <summary>How much of the button's height the icon takes, centered.</summary>
	private const float _iconHeight = 0.6f;

	/// <summary>How far the icon sits from the button's left edge, in the button's own units.</summary>
	private const float _iconInset = 16f;

	/// <summary>
	///     A cloned button carries the original's label and, with it, whatever localizer was keeping that label up
	///     to date.
	/// </summary>
	public static void Label(GenericButton button, string text)
	{
		foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
		{
			Write(label, text);
		}
	}

	/// <summary>
	///     One of ATH's icons on the left of the button, white like the label. The copy's own pictures go, so the
	///     original's icon does not show through. Called again, it only swaps the icon.
	/// </summary>
	public static void Icon(GenericButton button, UiIcon icon)
	{
		Image image = IconImage(button);

		image.sprite = IconSprite(icon);
		image.enabled = image.sprite != null;
	}

	/// <summary>
	///     Only the icon, centered, for a button too narrow for words. Called again, it only swaps the icon.
	/// </summary>
	public static void IconOnly(GenericButton button, UiIcon icon)
	{
		Label(button, string.Empty);
		Icon(button, icon);

		RectTransform rect = (RectTransform)button.transform.Find(_iconName);

		rect.anchorMin = new Vector2(0.5f, rect.anchorMin.y);
		rect.anchorMax = new Vector2(0.5f, rect.anchorMax.y);
		rect.pivot = new Vector2(0.5f, 0.5f);
		rect.anchoredPosition = Vector2.zero;
	}

	/// <summary>
	///     Keeps the label off the icon: it is centered in what is left right of the icon, and stays on one line so a
	///     narrow button never breaks it letter by letter. Needs the button laid out, because the icon's width
	///     follows the button's height.
	/// </summary>
	public static void ClearLabel(GenericButton button)
	{
		float height = ((RectTransform)button.transform).rect.height;
		float room = _iconInset * 2f + height * _iconHeight;

		foreach (TMP_Text label in button.GetComponentsInChildren<TMP_Text>(true))
		{
			label.margin = new Vector4(room, label.margin.y, _iconInset, label.margin.w);
			label.enableWordWrapping = false;
		}
	}

	/// <summary>Writes over a copied label for good: its localizer, which would write its own word back, goes.</summary>
	public static void Write(TMP_Text label, string text)
	{
		if (label == null)
		{
			return;
		}

		Localize localize = label.GetComponent<Localize>();

		if (localize != null)
		{
			Object.Destroy(localize);
		}

		label.text = text;
	}

	/// <summary>The button's own color, in every state the game paints a button in.</summary>
	public static void Paint(GenericButton button, Color hunt)
	{
		Color lit = Color.Lerp(hunt, Color.white, 0.35f);
		Color pressed = Color.Lerp(hunt, Color.white, 0.6f);
		Color deep = Color.Lerp(hunt, Color.black, 0.4f);
		Color deepLit = Color.Lerp(deep, Color.white, 0.3f);

		button.normalColor = hunt;
		button.hoverColor = lit;
		button.clickColor = pressed;
		button.selectedColor = deep;
		button.selectedHoverColor = deepLit;

		button.normalColor_disabled = Faded(hunt);
		button.hoverColor_disabled = Faded(lit);
		button.clickColor_disabled = Faded(pressed);
		button.selectedColor_disabled = Faded(deep);
		button.selectedHoverColor_disabled = Faded(deepLit);

		button.buttonImage.color = hunt;
	}

	/// <summary>The game's skull emote for the skull once the game has it loaded, ATH's own strip for the rest.</summary>
	private static Sprite IconSprite(UiIcon icon)
	{
		Sprite skull = icon == UiIcon.Skull ? EmojiSprites.Skull : null;

		if (skull == null)
		{
			return UiIconAtlas.Sprite(icon);
		}

		return skull;
	}

	private static Image IconImage(GenericButton button)
	{
		Transform existing = button.transform.Find(_iconName);

		if (existing != null)
		{
			return existing.GetComponent<Image>();
		}

		foreach (Image picture in button.GetComponentsInChildren<Image>(true))
		{
			if (picture == button.buttonImage)
			{
				continue;
			}

			picture.enabled = false;
		}

		return AddIcon(button);
	}

	/// <summary>A square as tall as most of the button, its width following its height.</summary>
	private static Image AddIcon(GenericButton button)
	{
		GameObject icon = new(_iconName, typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
		RectTransform rect = icon.GetComponent<RectTransform>();
		float margin = (1f - _iconHeight) * 0.5f;

		rect.SetParent(button.transform, false);
		rect.SetAsLastSibling();
		rect.anchorMin = new Vector2(0f, margin);
		rect.anchorMax = new Vector2(0f, 1f - margin);
		rect.pivot = new Vector2(0f, 0.5f);
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
		rect.anchoredPosition = new Vector2(_iconInset, 0f);

		AspectRatioFitter fitter = icon.GetComponent<AspectRatioFitter>();

		fitter.aspectMode = AspectRatioFitter.AspectMode.HeightControlsWidth;
		fitter.aspectRatio = 1f;

		Image image = icon.GetComponent<Image>();

		image.color = Color.white;
		image.preserveAspect = true;
		image.raycastTarget = false;

		return image;
	}

	/// <summary>Half there, which is what the game means by a disabled button.</summary>
	private static Color Faded(Color color)
	{
		return new Color(color.r, color.g, color.b, 0.5f);
	}
}
