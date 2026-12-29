using System.Collections.Generic;
using System.Globalization;
using AuthorTimeHunting.Util;
using TMPro;
using UnityEngine;
using Color = UnityEngine.Color;
using Object = UnityEngine.Object;

namespace AuthorTimeHunting.Start;

/// <summary>
///     The Start Banner: a copy of the game's "Round ending :)" text, in the same place and type, that shows the
///     attempt and the start lights while a level starts, each with a setting of its own. A level's last attempt is
///     announced as such.
/// </summary>
public class StartBanner
{
	/// <summary>How long the attempt number takes to roll over to the next one.</summary>
	private const float _rollSeconds = 0.35f;

	/// <summary>How far the numbers travel while rolling, in ems: the old one up and out, the new one up and in.</summary>
	private const float _rollTravel = 0.5f;

	/// <summary>
	///     The last attempt's call: how long the line with the number takes to leave, how long the call takes to come up in
	///     its place, how far it rises, in ems, and how much bigger it starts.
	/// </summary>
	private const float _leaveSeconds = 0.2f;

	private const float _callSeconds = 0.4f;

	private const float _callTravel = 0.35f;

	private const float _callGrowth = 0.3f;

	/// <summary>The banner's size against the game's "Round ending :)", which is far bigger than a caption needs.</summary>
	private const float _scale = 0.5f;

	/// <summary>The width every digit is drawn at, so the old number and the new one can sit on the same spot.</summary>
	private const float _digitWidth = 0.6f;

	private const string _finalAttempt = "Final Attempt - Make it count!";

	/// <summary>The same on a level that only ever had one.</summary>
	private const string _oneAttempt = "One Attempt - Make it count!";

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

	/// <summary>The attempt that is about to be replaced, while it is still the one on screen.</summary>
	private static readonly Color32 _waiting = Color.HudStyle.Surface.White;

	/// <summary>Where the replaced attempt fades to on its way out.</summary>
	private static readonly Color32 _replaced = Color.HudStyle.Text.Muted;

	/// <summary>The attempt being driven, once it has rolled in.</summary>
	private static readonly Color32 _current = Color.HudStyle.Status.Positive;

	private TMP_Text _label;

	private string _lampGlyph;

	private float _rollStarted;

	/// <summary>The attempt that last rolled in, so each one rolls exactly once.</summary>
	private int _rolledAttempt;

	/// <summary>The text on screen, or null before the first one.</summary>
	public TMP_Text Label => _label;

	/// <summary>
	///     Puts the attempt over the lamps, <paramref name="lit" /> of them lit, at the given opacity. Until
	///     <paramref name="rolled" />, the last attempt is still on screen; then the new one rolls in over it.
	///     <paramref name="limit" /> is how many attempts the level gives, 0 for any number.
	/// </summary>
	public void Draw(int attempt, int limit, bool rolled, int lit, float alpha)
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

		_label.text = Lines(attempt, limit, rolled, lit);
		_label.alpha = alpha;
		_label.gameObject.SetActive(true);
	}

	public void Hide()
	{
		if (_label == null)
		{
			return;
		}

		_label.gameObject.SetActive(false);
	}

	public void Dispose()
	{
		if (_label == null)
		{
			return;
		}

		Object.Destroy(_label.gameObject);
		_label = null;
	}

	/// <summary>The attempt over the lamps, without what the settings turn off.</summary>
	private string Lines(int attempt, int limit, bool rolled, int lit)
	{
		PluginConfig config = Plugin.Instance.MyConfig;
		List<string> lines = [];

		if (config.StartAttempt.Value)
		{
			lines.Add(Caption(attempt, limit, rolled));
		}

		if (config.StartLights.Value)
		{
			lines.Add(Lamps(lit));
		}

		return string.Join("<br>", lines);
	}

	/// <summary>"Attempt 2", "Attempt 2 of 3" under a limit, and words in place of the number once it is the last.</summary>
	private string Caption(int attempt, int limit, bool rolled)
	{
		if (limit == 1)
		{
			return Announcement(_oneAttempt);
		}

		if (limit > 0 && attempt >= limit && rolled)
		{
			return FinalCall(attempt, limit);
		}

		string total = limit > 0 ? $" of {limit}" : "";

		return $"Attempt {Reach()}{Number(attempt, rolled)}{total}";
	}

	/// <summary>The number's whole line is pushed up and out, then the call rises into its place, from big and red to amber.</summary>
	private string FinalCall(int attempt, int limit)
	{
		float since = Time.unscaledTime - _rollStarted;

		if (since < _leaveSeconds)
		{
			float gone = Eased(since / _leaveSeconds);
			string line = $"Attempt <mspace={Em(_digitWidth)}em>{attempt - 1}</mspace> of {limit}";

			return Reach() + Line(line, Color32.Lerp(_waiting, _replaced, gone), gone * _rollTravel, 1f - gone, 1f);
		}

		float here = Eased((since - _leaveSeconds) / _callSeconds);
		Color32 colour = Color32.Lerp(Color.HudStyle.Status.Alert, Color.HudStyle.Status.Close, here);

		return Reach() + Line(_finalAttempt, colour, (here - 1f) * _callTravel, here, 1f + _callGrowth * (1f - here));
	}

	/// <summary>In amber, in a line as tall as the one with the number, so the lamps stay where they are.</summary>
	private static string Announcement(string text)
	{
		return $"{Reach()}<color={_amberHex}>{text}</color>";
	}

	/// <summary>
	///     Like a slot machine: the old number is pushed up and out and goes grey, the new one rises into its place
	///     from below. Both sit on the same spot, the old one stepped back over before the new one is written. The
	///     old one is padded to the new one's width, so the line is as wide before the roll as after it.
	/// </summary>
	private string Number(int attempt, bool rolled)
	{
		string current = attempt.ToString();
		string previous = attempt > 1 ? (attempt - 1).ToString().PadLeft(current.Length) : new string(' ', current.Length);

		if (!rolled)
		{
			return Digits(previous, _waiting, 0f, 1f);
		}

		float eased = Eased((Time.unscaledTime - _rollStarted) / _rollSeconds);

		if (eased >= 1f)
		{
			return Digits(current, _current, 0f, 1f);
		}

		return Digits(previous, Color32.Lerp(_waiting, _replaced, eased), eased * _rollTravel, 1f - eased)
		       + Back(previous)
		       + Digits(current, _current, (eased - 1f) * _rollTravel, eased);
	}

	/// <summary>
	///     Two invisible digits as high and as low as a rolling number ever gets, taking no room. The line is then
	///     always as tall as it is mid-roll, so neither the word nor the lamps under it move while the number does.
	/// </summary>
	private static string Reach()
	{
		return $"<mspace={Em(_digitWidth)}em><alpha=#00><voffset={Em(_rollTravel)}em>0</voffset>"
		       + $"<space=-{Em(_digitWidth)}em><voffset=-{Em(_rollTravel)}em>0</voffset>"
		       + $"<space=-{Em(_digitWidth)}em></mspace><alpha=#FF>";
	}

	/// <summary>A whole line lifted by <paramref name="lift" /> ems, at an opacity and a size against the banner's own.</summary>
	private static string Line(string text, Color32 colour, float lift, float opacity, float size)
	{
		return $"<voffset={Em(lift)}em><size={Mathf.RoundToInt(size * 100f)}%><alpha=#{Alpha(opacity)}>"
		       + $"<color={Color.ToHex(colour)}>{text}</color></size></voffset><alpha=#FF>";
	}

	/// <summary>A number at a fixed width per digit, lifted by <paramref name="lift" /> ems, at an opacity.</summary>
	private static string Digits(string number, Color32 colour, float lift, float opacity)
	{
		return $"<mspace={Em(_digitWidth)}em><voffset={Em(lift)}em><alpha=#{Alpha(opacity)}>"
		       + $"<color={Color.ToHex(colour)}>{number}</color></voffset></mspace><alpha=#FF>";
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

	private static string Alpha(float opacity)
	{
		return Mathf.RoundToInt(Mathf.Clamp01(opacity) * 255f).ToString("X2");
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

	private static string LitHex(int lit)
	{
		if (lit == _green)
		{
			return _greenHex;
		}

		return lit == _red ? _redHex : _amberHex;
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

		_label = copy.GetComponent<TMP_Text>();
		_label.enableAutoSizing = false;
		_label.fontSize *= _scale;
		_label.enableWordWrapping = false;
		_lampGlyph = GlyphChoice.First(_label, _lampGlyphs);
	}
}
