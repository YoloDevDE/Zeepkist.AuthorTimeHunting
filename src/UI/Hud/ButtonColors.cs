using UnityEngine;

namespace AuthorTimeHunting.UI.Hud;

/// <summary>The colors one of the game's buttons came with, to give them back after ATH painted it.</summary>
public class ButtonColors
{
	private readonly Color _normal;

	private readonly Color _hover;

	private readonly Color _click;

	private readonly Color _selected;

	private readonly Color _selectedHover;

	private readonly Color _normalDisabled;

	private readonly Color _hoverDisabled;

	private readonly Color _clickDisabled;

	private readonly Color _selectedDisabled;

	private readonly Color _selectedHoverDisabled;

	private readonly Color _image;

	public ButtonColors(GenericButton button)
	{
		_normal = button.normalColor;
		_hover = button.hoverColor;
		_click = button.clickColor;
		_selected = button.selectedColor;
		_selectedHover = button.selectedHoverColor;
		_normalDisabled = button.normalColor_disabled;
		_hoverDisabled = button.hoverColor_disabled;
		_clickDisabled = button.clickColor_disabled;
		_selectedDisabled = button.selectedColor_disabled;
		_selectedHoverDisabled = button.selectedHoverColor_disabled;
		_image = button.buttonImage.color;
	}

	public void Apply(GenericButton button)
	{
		button.normalColor = _normal;
		button.hoverColor = _hover;
		button.clickColor = _click;
		button.selectedColor = _selected;
		button.selectedHoverColor = _selectedHover;
		button.normalColor_disabled = _normalDisabled;
		button.hoverColor_disabled = _hoverDisabled;
		button.clickColor_disabled = _clickDisabled;
		button.selectedColor_disabled = _selectedDisabled;
		button.selectedHoverColor_disabled = _selectedHoverDisabled;
		button.buttonImage.color = _image;
	}
}
