using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AuthorTimeHunting.Util;
using TMPro;
using UnityEngine;
using Color = UnityEngine.Color;
using Logger = AuthorTimeHunting.Util.Logger;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Start;

/// <summary>
///     The Start Banner: a copy of the game's "Round ending :)" text, in the same place and type, that shows the
///     attempt, which level it is on and the start lights while a level starts, each with a setting of its own. A level's last
///     attempt turns
///     red.
/// </summary>
public class StartBanner
{
	/// <summary>How long the attempt number takes to roll over to the next one.</summary>
	private const float _rollSeconds = 0.25f;

	/// <summary>The share of the roll the old digits take to leave, and how far the new ones swing past their place.</summary>
	private const float _leaveShare = 0.6f;

	private const float _swing = 1.4f;

	/// <summary>How much bigger the new digits get once they are there, and how small the old ones leave.</summary>
	private const float _popGrowth = 0.4f;

	private const float _leaveSize = 0.5f;

	/// <summary>How far a digit's middle is over its baseline, in ems, so it grows around its middle.</summary>
	private const float _digitMiddle = 0.35f;

	/// <summary>How long the new digits take to get the number's color and their own size back.</summary>
	private const float _settleSeconds = 0.25f;

	/// <summary>How long the banner takes to come up.</summary>
	private const float _appearSeconds = 0.12f;

	/// <summary>How far the numbers travel while rolling, in ems: the old one up and out, the new one up and in.</summary>
	private const float _rollTravel = 0.5f;

	/// <summary>The banner's size against the game's "Round ending :)", which is far bigger than a caption needs.</summary>
	private const float _scale = 0.62f;

	/// <summary>How big the level's line is against the attempt's, in percent.</summary>
	private const int _levelSize = 45;

	/// <summary>The width every digit is drawn at, so the old number and the new one can sit on the same spot.</summary>
	private const float _digitWidth = 0.6f;

	private const int _lamps = 3;

	private const int _red = 1;

	private const int _green = 3;

	/// <summary>
	///     The lamp, in order of preference, from the big filled circle down to a letter every font on earth has.
	/// </summary>
	private static readonly string[] _lampGlyphs = ["●", "⬤", "◉", "•", "O"];

	private static readonly string _unlitHex = Color.ToHex(Color.HudStyle.Surface.Unlit);

	private static readonly string _redHex = Color.ToHex(Color.HudStyle.Status.Alert);

	private static readonly string _amberHex = Color.ToHex(Color.HudStyle.Status.Close);

	private static readonly string _greenHex = Color.ToHex(Color.HudStyle.Status.Positive);

	/// <summary>The number and the limit while they rest.</summary>
	private static readonly Color32 _number = Color.HudStyle.Attempt.Number;

	/// <summary>The number and the limit on a level's last attempt.</summary>
	private static readonly Color32 _last = Color.HudStyle.Attempt.Last;

	/// <summary>The words around the number.</summary>
	private static readonly Color32 _words = Color.HudStyle.Surface.White;

	/// <summary>Where the replaced attempt fades to on its way out.</summary>
	private static readonly Color32 _replaced = Color.HudStyle.Text.Muted;

	/// <summary>The color new digits come in with, before they settle to the number's.</summary>
	private static readonly Color32 _arriving = Color.HudStyle.Surface.White;

	/// <summary>The banner's own canvas, which lifts it over the game's black circle.</summary>
	private Canvas _canvas;

	/// <summary>The canvas of the black circle a respawn hides behind, or null when it was not found.</summary>
	private Canvas _circle;

	private TMP_Text _label;

	private string _lampGlyph;

	private float _rollStarted;

	/// <summary>The attempt that last rolled in, so each one rolls exactly once.</summary>
	private int _rolledAttempt;

	/// <summary>When the banner came up, or below 0 while it is hidden.</summary>
	private float _shownAt = -1f;

	/// <summary>The text on screen, or null before the first one.</summary>
	public TMP_Text Label => _label;

	public void Dispose()
	{
		if (_label == null)
		{
			return;
		}

		Object.Destroy(_label.gameObject);
		_label = null;
	}

	/// <summary>
	///     Puts the attempt over the lamps, <paramref name="lit" /> of them lit, at the given opacity. Until
	///     <paramref name="rolled" />, the last attempt is still on screen; then the new one rolls in over it.
	///     <paramref name="limit" /> is how many attempts the level gives, 0 for any number, and <paramref name="level" />
	///     stands small under it.
	/// </summary>
	public void Draw(int attempt, int limit, string level, bool rolled, int lit, float alpha)
	{
		if (_label == null)
		{
			Create();
		}

		if (_label == null)
		{
			return;
		}

		if (rolled && _rolledAttempt != attempt)
		{
			_rolledAttempt = attempt;
			_rollStarted = Time.unscaledTime;
		}

		if (_shownAt < 0f)
		{
			_shownAt = Time.unscaledTime;
		}

		float appeared = Mathf.Clamp01((Time.unscaledTime - _shownAt) / _appearSeconds);

		_label.text = Lines(attempt, limit, level, rolled, lit);
		_label.alpha = Mathf.Min(alpha, appeared);
		_label.gameObject.SetActive(true);
		Lift();
	}

	public void Hide()
	{
		_rolledAttempt = 0;
		_shownAt = -1f;

		if (_label == null)
		{
			return;
		}

		_label.gameObject.SetActive(false);
	}

	/// <summary>Goes into the color itself: a color tag after an alpha tag makes the text opaque again.</summary>
	private static string Alpha(float opacity)
	{
		return Mathf.RoundToInt(Mathf.Clamp01(opacity) * 255f).ToString("X2");
	}

	/// <summary>A step back over <paramref name="number" />, so what follows is written on top of it.</summary>
	private static string Back(string number)
	{
		if (number.Length == 0)
		{
			return "";
		}

		return $"<space=-{Em(number.Length * _digitWidth)}em>";
	}

	/// <summary>
	///     A number at a fixed width per digit, lifted by <paramref name="lift" /> ems, at an opacity and a size against the
	///     banner's own.
	/// </summary>
	private static string Digits(string number, Color32 colour, float lift, float opacity, float size)
	{
		return $"<mspace={Em(_digitWidth)}em><voffset={Em(lift - (size - 1f) * _digitMiddle)}em>" +
		       $"<size={Mathf.RoundToInt(size * 100f)}%><color={Color.ToHex(colour)}{Alpha(opacity)}>{number}</color></size>" +
		       "</voffset></mspace>";
	}

	/// <summary>A share of an animation's time, slow at both ends.</summary>
	private static float Eased(float share)
	{
		return Mathf.SmoothStep(0f, 1f, share);
	}

	private static string Em(float value)
	{
		return value.ToString("0.00", CultureInfo.InvariantCulture);
	}

	private static string LitHex(int lit)
	{
		if (lit == _green)
		{
			return _greenHex;
		}

		return lit == _red ? _redHex : _amberHex;
	}

	/// <summary>The size of the new digits: they grow as they come in and shrink back while they settle.</summary>
	private static float Popped(float share, float settled)
	{
		return 1f + _popGrowth * Eased(share) * (1f - settled);
	}

	/// <summary>
	///     Two invisible digits as high and as low as a rolling number ever gets, taking no room. The line is then
	///     always as tall as it is mid-roll, so neither the word nor the lamps under it move while the number does.
	/// </summary>
	private static string Reach()
	{
		return $"<mspace={Em(_digitWidth)}em><alpha=#00><voffset={Em(_rollTravel)}em>0</voffset>" +
		       $"<space=-{Em(_digitWidth)}em><voffset=-{Em(_rollTravel)}em>0</voffset>" +
		       $"<space=-{Em(_digitWidth)}em></mspace><alpha=#FF>";
	}

	/// <summary>A share of an animation's time that shoots a little past its end and swings back.</summary>
	private static float Swung(float share)
	{
		float left = Mathf.Clamp01(share) - 1f;

		return 1f + (_swing + 1f) * left * left * left + _swing * left * left;
	}

	/// <summary>" of 3", or nothing without a limit.</summary>
	private static string Total(int limit, Color32 color)
	{
		if (limit <= 0)
		{
			return "";
		}

		return $"<color={Color.ToHex(_words)}> of </color><color={Color.ToHex(color)}>{limit}</color>";
	}

	/// <summary>"Attempt 2", or "Attempt 2 of 3" under a limit. Both numbers have one color, and turn red on the last one.</summary>
	private string Caption(int attempt, int limit, bool rolled)
	{
		bool last = limit > 0 && attempt >= limit;
		float settled = rolled ? Eased((Time.unscaledTime - _rollStarted - _rollSeconds) / _settleSeconds) : 0f;
		Color32 limitColor = Color32.Lerp(_number, last ? _last : _number, settled);

		return $"<color={Color.ToHex(_words)}>Attempt </color>{Reach()}" +
		       $"{Number(attempt, rolled, settled, last ? _last : _number)}{Total(limit, limitColor)}";
	}

	/// <summary>
	///     The game's text lives under a panel it only switches on when a round ends, so the copy hangs one level up
	///     where it can be seen while driving. Everything on it but the text itself is dropped, so the game's own
	///     scripts cannot write over it.
	/// </summary>
	private void Create()
	{
		if (PlayerManager.Instance == null || PlayerManager.Instance.currentMaster == null)
		{
			return;
		}

		OnlineGameplayUI ui = PlayerManager.Instance.currentMaster.OnlineGameplayUI;

		if (ui == null || ui.RoundOverText == null || ui.EndRoundBuffer == null)
		{
			return;
		}

		GameObject copy = Object.Instantiate(ui.RoundOverText.gameObject, ui.EndRoundBuffer.transform.parent, true);
		copy.name = nameof(StartBanner);

		foreach (MonoBehaviour behaviour in copy.GetComponents<MonoBehaviour>())
		{
			if (behaviour is TMP_Text)
			{
				continue;
			}

			Object.Destroy(behaviour);
		}

		AnimateWhitePanel circle = Object.FindObjectOfType<AnimateWhitePanel>();

		_shownAt = -1f;
		_canvas = copy.AddComponent<Canvas>();
		_circle = circle == null ? null : circle.GetComponentInParent<Canvas>();
		_label = copy.GetComponent<TMP_Text>();
		_label.enableAutoSizing = false;
		_label.fontSize *= _scale;
		_label.enableWordWrapping = false;
		_lampGlyph = GlyphChoice.First(_label, _lampGlyphs);
		LogCanvases();
	}

	/// <summary>One lamp red, then two amber, then all three green.</summary>
	private string Lamps(int lit)
	{
		string lamps = "";

		for (int lamp = 0; lamp < _lamps; lamp++)
		{
			string hex = lamp < lit ? LitHex(lit) : _unlitHex;

			lamps += $"<color={hex}>{_lampGlyph}</color>";
			lamps += lamp < _lamps - 1 ? " " : "";
		}

		return lamps;
	}

	/// <summary>Over the black circle while that is there. Otherwise where the game's own text is, under its menus.</summary>
	private void Lift()
	{
		bool lifted = _circle != null && AnimateWhitePanel.IsAnimating;

		_canvas.overrideSorting = lifted;

		if (!lifted)
		{
			return;
		}

		_canvas.sortingOrder = _circle.rootCanvas.sortingOrder + 1;
	}

	/// <summary>The attempt over the lamps, without what the settings turn off.</summary>
	private string Lines(int attempt, int limit, string level, bool rolled, int lit)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		List<string> lines = [];

		if (config.StartAttempt.Value)
		{
			lines.Add(Caption(attempt, limit, rolled));
		}

		if (config.StartLevel.Value)
		{
			lines.Add($"<size={_levelSize}%><color={Color.ToHex(_replaced)}>{level}</color></size>");
		}

		if (config.StartLights.Value)
		{
			lines.Add(Lamps(lit));
		}

		return string.Join("<br>", lines);
	}

	/// <summary>Only an overlay canvas can be lifted over another one, so the log says what the two are.</summary>
	private void LogCanvases()
	{
		Canvas root = _canvas.rootCanvas;
		string circle = _circle == null ? "not found" : $"{_circle.rootCanvas.renderMode} at {_circle.rootCanvas.sortingOrder}";

		Logger.LogDebug($"StartBanner: On '{root.name}', {root.renderMode} at {root.sortingOrder}. The black circle: {circle}.");
	}

	/// <summary>
	///     Like an odometer: only the digits that change roll. The old ones leave upward and go grey, the new ones rise from
	///     below, pop up in white and settle to <paramref name="resting" />. Both sit on the same spot, and the old number is
	///     padded, so the line is as wide before the roll as after it.
	/// </summary>
	private string Number(int attempt, bool rolled, float settled, Color32 resting)
	{
		string current = attempt.ToString();
		string previous = attempt > 1 ? (attempt - 1).ToString().PadLeft(current.Length) : new string(' ', current.Length);

		if (!rolled)
		{
			return Digits(previous, _number, 0f, 1f, 1f);
		}

		int kept = current.Zip(previous, (now, before) => now == before).TakeWhile(same => same).Count();
		float share = Mathf.Clamp01((Time.unscaledTime - _rollStarted) / _rollSeconds);
		float gone = Eased(share / _leaveShare);
		string leaving = previous.Substring(kept);

		return Digits(current.Substring(0, kept), Color32.Lerp(_number, resting, settled), 0f, 1f, 1f) +
		       Digits(
			       leaving,
			       Color32.Lerp(_number, _replaced, gone),
			       gone * _rollTravel,
			       1f - gone,
			       Mathf.Lerp(1f, _leaveSize, gone)
		       ) + Back(leaving) + Digits(
			       current.Substring(kept),
			       Color32.Lerp(_arriving, resting, settled),
			       (Swung(share) - 1f) * _rollTravel,
			       Eased(share),
			       Popped(share, settled)
		       );
	}
}
