using AuthorTimeHunting.Entities;
using AuthorTimeHunting.States.Ath;
using AuthorTimeHunting.Util;
using TMPro;
using UnityEngine;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>The game's own finish panel, answering the question this mode actually asks.</summary>
public class FinishVerdict
{
	private const string _authorWord = "AUTHOR TIME";

	private const string _goldWord = "GOLD";

	private const string _missWord = "NO MEDAL";

	/// <summary>What a medal changes, in the smaller type a caption is read in.</summary>
	private const string _authorNote = "Respawn to continue";

	private const string _goldNote = "You can now skip without a penalty!";

	private const string _keepGoing = "Keep going!";

	private const string _acquired = " acquired!";

	private static readonly string _white = Color.ToHex(Color.Style.Surface.White);

	private static readonly string _gap = Color.ToHex(Color.Zeepkist.Medal.Gold);

	private static readonly string _authorColor = Color.ToHex(Color.Zeepkist.Medal.AuthorText);

	private static readonly string _missColor = Color.ToHex(Color.Style.Status.Penalty);

	private static readonly string _aheadColor = Color.ToHex(Color.Style.Status.Positive);

	private static readonly string _labelColor = Color.ToHex(Color.Style.Text.Muted);

	private TMP_Text _label;

	private string _replaced;

	/// <summary>What the label wrote its sprites against, so it can be given back the way it was.</summary>
	private TMP_SpriteAsset _replacedSprites;

	/// <summary>The last thing written here, so a restore can tell its own text from the game's.</summary>
	private string _written;

	public void Draw(TMP_Text label, AthCtx ctx, MedalSpriteAsset medals)
	{
		if (label == null)
		{
			return;
		}

		if (_label != label)
		{
			Restore();
		}

		if (_label == null)
		{
			_label = label;
			_replaced = label.text;
			_replacedSprites = label.spriteAsset;
		}

		_written = Verdict(ctx, medals.Install(label) ? medals : null);
		label.text = _written;
	}

	/// <summary>
	///     Gives the panel back, and only puts the old text back if the verdict is still the thing on it.
	/// </summary>
	public void Restore()
	{
		if (_label == null)
		{
			return;
		}

		if (_label.text == _written)
		{
			_label.text = _replaced;
		}

		_label.spriteAsset = _replacedSprites;

		_label = null;
		_replaced = null;
		_replacedSprites = null;
		_written = null;
	}

	/// <summary>What the run was worth: the medal, the run's time against the author time under it, then what next.</summary>
	private static string Verdict(AthCtx ctx, MedalSpriteAsset medals)
	{
		switch (ctx.LastRunMedalStatus)
		{
			case LevelStatus.Author:
				return Line(Head(medals, MedalSpriteAsset.Author, _authorWord + _acquired, _authorColor), ctx, false,
					_authorNote);

			case LevelStatus.Gold when ctx.LastRunMedalWasNew:
				return Line(Head(medals, MedalSpriteAsset.Gold, _goldWord + _acquired, _gap), ctx, true, _goldNote);

			default:
				return Line(Head(medals, MedalSpriteAsset.OhNo, _missWord + " " + _keepGoing, _missColor), ctx, false,
					"");
		}
	}

	/// <summary>
	///     Your time, the medal time it is measured against - gold for a new gold, the author time otherwise - and
	///     the gap between them, green under it and gold over it.
	/// </summary>
	private static string Result(AthCtx ctx, bool againstGold)
	{
		string yours = Labelled("Your time", TimeFormatter.FormatTime(ctx.LastRunTime));
		double target = againstGold ? ctx.CurrentLevel?.GoldTime ?? 0d : ctx.CurrentLevel?.AuthorTime ?? 0d;

		if (target <= 0d)
		{
			return yours;
		}

		double delta = ctx.LastRunTime - target;
		string color = delta <= 0d ? _aheadColor : _gap;
		string medal = Labelled(againstGold ? "Gold time" : "Author time", TimeFormatter.FormatTime(target));

		return $"{yours}<br>{medal}<br><color={color}>{TimeFormatter.FormatDelta(delta)}</color>";
	}

	private static string Labelled(string label, string time)
	{
		return $"<color={_labelColor}>{label}</color>  {time}";
	}

	/// <summary>The medal over its name, the name in the medal's color, in a smaller type than the game's.</summary>
	private static string Head(MedalSpriteAsset medals, int medal, string word, string color)
	{
		string named = $"<size=70%><color={color}>{word}</color></size>";

		if (medals == null || !medals.Has(medal))
		{
			return named;
		}

		return MedalSpriteAsset.Tag(medal, _white) + "<br>" + named;
	}

	/// <summary>The verdict, the run's time right under it, and the caption in the smaller type captions are read in.</summary>
	private static string Line(string verdict, AthCtx ctx, bool againstGold, string note)
	{
		string result = $"{verdict}<br><size=60%>{Result(ctx, againstGold)}</size>";

		if (string.IsNullOrEmpty(note))
		{
			return result;
		}

		return $"{result}<br><br><size=60%>{note}</size>";
	}
}
