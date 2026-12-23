using System;
using UnityEngine;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>The button and key pictures of the menu's hint bar, from Kenney's Input Prompts (CC0).</summary>
public class PromptArt : IDisposable
{
	private readonly AthImage _a = new("AuthorTimeHunting.Prompts.XboxA.png");

	private readonly AthImage _arrows = new("AuthorTimeHunting.Prompts.Arrows.png");

	private readonly AthImage _b = new("AuthorTimeHunting.Prompts.XboxB.png");

	private readonly AthImage _backspace = new("AuthorTimeHunting.Prompts.Backspace.png");

	private readonly AthImage _click = new("AuthorTimeHunting.Prompts.Click.png");

	private readonly AthImage _dpad = new("AuthorTimeHunting.Prompts.XboxDpad.png");

	private readonly AthImage _dpadAll = new("AuthorTimeHunting.Prompts.XboxDpadAll.png");

	private readonly AthImage _escape = new("AuthorTimeHunting.Prompts.Escape.png");

	public Texture2D A => _a.Texture;

	public Texture2D B => _b.Texture;

	/// <summary>The d-pad with left and right lit.</summary>
	public Texture2D Dpad => _dpad.Texture;

	/// <summary>The d-pad with all four ways lit: moving through the menu.</summary>
	public Texture2D DpadAll => _dpadAll.Texture;

	public Texture2D Escape => _escape.Texture;

	public Texture2D Backspace => _backspace.Texture;

	/// <summary>The arrow keys with left and right lit.</summary>
	public Texture2D Arrows => _arrows.Texture;

	/// <summary>The mouse with its left button lit.</summary>
	public Texture2D Click => _click.Texture;

	public void Dispose()
	{
		_a.Dispose();
		_b.Dispose();
		_dpad.Dispose();
		_dpadAll.Dispose();
		_escape.Dispose();
		_backspace.Dispose();
		_arrows.Dispose();
		_click.Dispose();
	}
}
