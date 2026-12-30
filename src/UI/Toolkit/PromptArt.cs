using System;
using UnityEngine;

namespace AuthorTimeHunting.UI.Toolkit;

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

	private readonly AthImage _keyE = new("AuthorTimeHunting.Prompts.KeyE.png");

	private readonly AthImage _keyQ = new("AuthorTimeHunting.Prompts.KeyQ.png");

	private readonly AthImage _leftBumper = new("AuthorTimeHunting.Prompts.XboxLB.png");

	private readonly AthImage _leftStick = new("AuthorTimeHunting.Prompts.XboxStickLeft.png");

	private readonly AthImage _rightBumper = new("AuthorTimeHunting.Prompts.XboxRB.png");

	private readonly AthImage _rightClick = new("AuthorTimeHunting.Prompts.RightClick.png");

	private readonly AthImage _rightStick = new("AuthorTimeHunting.Prompts.XboxStickRight.png");

	private readonly AthImage _wheel = new("AuthorTimeHunting.Prompts.Wheel.png");

	private readonly AthImage _y = new("AuthorTimeHunting.Prompts.XboxY.png");

	public Texture2D A => _a.Texture;

	public Texture2D B => _b.Texture;

	public Texture2D Y => _y.Texture;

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

	/// <summary>The mouse with its right button lit.</summary>
	public Texture2D RightClick => _rightClick.Texture;

	public Texture2D LeftStick => _leftStick.Texture;

	/// <summary>The right stick, pushed up and down: scrolling.</summary>
	public Texture2D RightStick => _rightStick.Texture;

	/// <summary>The mouse with its wheel lit.</summary>
	public Texture2D Wheel => _wheel.Texture;

	public Texture2D LeftBumper => _leftBumper.Texture;

	public Texture2D RightBumper => _rightBumper.Texture;

	public Texture2D KeyQ => _keyQ.Texture;

	public Texture2D KeyE => _keyE.Texture;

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
		_rightClick.Dispose();
		_leftStick.Dispose();
		_rightStick.Dispose();
		_wheel.Dispose();
		_y.Dispose();
		_leftBumper.Dispose();
		_rightBumper.Dispose();
		_keyQ.Dispose();
		_keyE.Dispose();
	}
}
