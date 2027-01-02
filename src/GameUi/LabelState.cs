using TMPro;
using UnityEngine;

namespace AuthorTimeHunting.GameUi;

/// <summary>What a label looked like before ATH took it over.</summary>
public readonly struct LabelState
{
	public LabelState(
		TextOverflowModes overflow,
		bool autoSizing,
		float fontSize,
		bool wordWrapping,
		TMP_SpriteAsset spriteAsset,
		TextAlignmentOptions alignment,
		Vector3 scale,
		Vector3 position
	)
	{
		Overflow = overflow;
		AutoSizing = autoSizing;
		FontSize = fontSize;
		WordWrapping = wordWrapping;
		SpriteAsset = spriteAsset;
		Alignment = alignment;
		Scale = scale;
		Position = position;
	}

	public TextOverflowModes Overflow { get; }
	public bool AutoSizing { get; }
	public float FontSize { get; }
	public bool WordWrapping { get; }

	/// <summary>Normally none at all - a label picks TMP's default until it is handed its own.</summary>
	public TMP_SpriteAsset SpriteAsset { get; }

	public TextAlignmentOptions Alignment { get; }

	public Vector3 Scale { get; }

	public Vector3 Position { get; }
}
