using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>
///     The mod's picture on the game's loading screen while a hunt starts or runs, darkened so the white spinner and
///     the text on top of it stay readable.
/// </summary>
public class LoadingBackdrop
{
	private const string _name = "ATH Loading Backdrop";

	/// <summary>How much of the picture's brightness is kept under the game's white spinner.</summary>
	private const float _brightness = 0.4f;

	private readonly AthImage _picture;

	private GameObject _backdrop;

	private bool _covering;

	public LoadingBackdrop(AthImage picture)
	{
		_picture = picture;
	}

	/// <summary>Puts the picture on the loading screen on screen and on every one that comes until <see cref="Uncover" />.</summary>
	public void Cover()
	{
		if (_covering)
		{
			return;
		}

		_covering = true;
		SceneManager.sceneLoaded += OnSceneLoaded;
		Place();
	}

	public void Uncover()
	{
		if (!_covering)
		{
			return;
		}

		_covering = false;
		SceneManager.sceneLoaded -= OnSceneLoaded;

		if (_backdrop != null)
		{
			Object.Destroy(_backdrop);
		}

		_backdrop = null;
	}

	/// <summary>
	///     The game opens its loading screen in <c>SetupGame.Awake</c>, which has run by the time the scene counts
	///     as loaded.
	/// </summary>
	private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
	{
		Place();
	}

	/// <summary>A scene change destroys the picture with the loading screen, so a new one gets a new picture.</summary>
	private void Place()
	{
		if (_backdrop != null || _picture.Texture == null)
		{
			return;
		}

		SetupGame setup = Object.FindObjectOfType<SetupGame>();

		if (setup == null || setup.LevelLoadingUI == null)
		{
			return;
		}

		Transform loading = setup.LevelLoadingUI.transform;
		int index = BackIndex(loading);

		_backdrop = Build(loading, index);
		Logger.LogInfo($"LoadingBackdrop: On '{loading.name}' at child {index} of {loading.childCount}.");
	}

	/// <summary>
	///     Right after the children that fill the whole loading screen - its own background - and before everything
	///     drawn on top of that.
	/// </summary>
	private static int BackIndex(Transform loading)
	{
		int index = 0;

		foreach (Transform child in loading)
		{
			if (!FillsParent(child))
			{
				break;
			}

			index = child.GetSiblingIndex() + 1;
		}

		return index;
	}

	private static bool FillsParent(Transform child)
	{
		RectTransform rect = child as RectTransform;

		return rect != null && rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one
		       && child.GetComponent<Graphic>() != null;
	}

	private GameObject Build(Transform loading, int index)
	{
		Texture2D texture = _picture.Texture;
		GameObject backdrop = new(_name, typeof(RectTransform), typeof(RawImage), typeof(AspectRatioFitter));

		backdrop.transform.SetParent(loading, false);
		backdrop.transform.SetSiblingIndex(index);

		RawImage image = backdrop.GetComponent<RawImage>();
		image.texture = texture;
		image.color = new Color(_brightness, _brightness, _brightness, 1f);
		image.raycastTarget = false;

		AspectRatioFitter fitter = backdrop.GetComponent<AspectRatioFitter>();
		fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
		fitter.aspectRatio = (float)texture.width / texture.height;

		return backdrop;
	}
}
