using UnityEngine;
using UnityEngine.UI;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.GameUi;

/// <summary>
///     The level's picture behind the game's pause menu and settings during a break, darkened like on the Break
///     Screen, so the menus do not open over the photo mode camera.
/// </summary>
public class BreakBackdrop
{
	private const string _name = "ATH Break Backdrop";

	/// <summary>How much of the picture's brightness is kept under the menu.</summary>
	private const float _brightness = 0.3f;

	private GameObject _backdrop;

	/// <summary>
	///     On a canvas of its own, one step below the one the menu is drawn on, so it covers the race but never the
	///     menu. Without a picture, the menu shows over black.
	/// </summary>
	public void Show(PauseMenuUI menu, Texture2D picture)
	{
		if (_backdrop != null)
		{
			return;
		}

		Canvas canvas = menu.GetComponentInParent<Canvas>(true);

		if (canvas == null)
		{
			Logger.LogWarning("BreakBackdrop: The pause menu has no canvas.");
			return;
		}

		int order = SortingOrder(canvas) - 1;

		_backdrop = Build(order, picture);
		Logger.LogDebug($"BreakBackdrop: At sorting order {order}, under '{canvas.name}' "
		                + $"(override {canvas.overrideSorting}, root '{canvas.rootCanvas.name}' at "
		                + $"{canvas.rootCanvas.sortingOrder}), with {(picture == null ? "no picture" : "a picture")}.");
	}

	public void Hide()
	{
		if (_backdrop != null)
		{
			Object.Destroy(_backdrop);
		}

		_backdrop = null;
	}

	/// <summary>The order the canvas is drawn in: its own if it overrides the sorting, its root's otherwise.</summary>
	private static int SortingOrder(Canvas canvas)
	{
		return canvas.overrideSorting ? canvas.sortingOrder : canvas.rootCanvas.sortingOrder;
	}

	private static GameObject Build(int order, Texture2D picture)
	{
		GameObject backdrop = new(_name, typeof(Canvas));
		Canvas canvas = backdrop.GetComponent<Canvas>();

		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = order;

		GameObject image = new("Picture", typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));

		image.transform.SetParent(backdrop.transform, false);

		RawImage raw = image.GetComponent<RawImage>();
		raw.texture = picture;
		raw.color = picture == null ? Color.black : new Color(_brightness, _brightness, _brightness, 1f);
		raw.raycastTarget = false;

		AspectRatioFitter fitter = image.GetComponent<AspectRatioFitter>();
		fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
		fitter.aspectRatio = picture == null ? 16f / 9f : (float)picture.width / picture.height;

		return backdrop;
	}
}
