using TMPro;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>One of the game's labels while ATH writes on it, and what it had before, so it can be given back.</summary>
public class BorrowedLabel
{
	private TMP_Text _label;

	private string _replaced;

	private TMP_FontAsset _replacedFont;

	private TMP_SpriteAsset _replacedSprites;

	/// <summary>The last thing written here, so giving back can tell ATH's text from the game's.</summary>
	private string _written;

	/// <summary>
	///     Takes the label over, noting down what it had. Called before anything else changes it, or the change is
	///     what would be handed back.
	/// </summary>
	public void Take(TMP_Text label)
	{
		if (label == null || _label == label)
		{
			return;
		}

		GiveBack();

		_label = label;
		_replaced = label.text;
		_replacedSprites = label.spriteAsset;
		_replacedFont = label.font;
	}

	/// <summary>Draws the label in <paramref name="font" /> until it is given back. Null leaves the game's font.</summary>
	public void UseFont(TMP_FontAsset font)
	{
		if (_label == null || font == null || _label.font == font)
		{
			return;
		}

		_label.font = font;
	}

	/// <summary>
	///     Every part of the text carries its own color, so the label's color is left to the game - its alpha is what
	///     makes the prompt blink. The text is only set when it changes, so the mesh is not rebuilt every frame.
	/// </summary>
	public void Write(string text)
	{
		if (_label == null || _label.text == text)
		{
			return;
		}

		_written = text;
		_label.text = text;
	}

	/// <summary>Puts the old text back only while ATH's is still the one on it - the game may have written since.</summary>
	public void GiveBack()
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
		_label.font = _replacedFont;

		_label = null;
		_replaced = null;
		_replacedSprites = null;
		_replacedFont = null;
		_written = null;
	}
}
