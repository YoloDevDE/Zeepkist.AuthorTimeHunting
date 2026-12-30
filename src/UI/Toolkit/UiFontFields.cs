using HarmonyLib;
using Imui.Rendering;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace AuthorTimeHunting.UI.Toolkit;

/// <summary>
///     Everything an Imui text drawer knows about its font, which Imui keeps private: read, to trade it with another
///     drawer. Making one throws when this Imui keeps its font in other fields.
/// </summary>
public class UiFontFields
{
	private readonly AccessTools.FieldRef<ImTextDrawer, bool> _atlasDirty = Field<bool>("atlasDirty");

	private readonly AccessTools.FieldRef<ImTextDrawer, float> _descentLine = Field<float>("descentLine");

	private readonly AccessTools.FieldRef<ImTextDrawer, ImTextDrawer.GlyphData[]> _ellipsisGlyphs =
		Field<ImTextDrawer.GlyphData[]>("ellipsisGlyphs");

	private readonly AccessTools.FieldRef<ImTextDrawer, string> _ellipsisText = Field<string>("ellipsisStr");

	private readonly AccessTools.FieldRef<ImTextDrawer, float> _ellipsisWidth = Field<float>("ellipsisWidth");

	private readonly AccessTools.FieldRef<ImTextDrawer, FontAsset> _fontAsset = Field<FontAsset>("fontAsset");

	private readonly AccessTools.FieldRef<ImTextDrawer, ImTextDrawer.GlyphData[]> _glyphs =
		Field<ImTextDrawer.GlyphData[]>("glyphsLookup");

	private readonly AccessTools.FieldRef<ImTextDrawer, float> _lineHeight = Field<float>("lineHeight");

	private readonly AccessTools.FieldRef<ImTextDrawer, ImGlyphRenderMode> _renderMode =
		Field<ImGlyphRenderMode>("renderMode");

	private readonly AccessTools.FieldRef<ImTextDrawer, float> _renderSize = Field<float>("renderSize");

	/// <summary>Trades the font of one drawer for the other's.</summary>
	public void Swap(ImTextDrawer first, ImTextDrawer second)
	{
		(_fontAsset(first), _fontAsset(second)) = (_fontAsset(second), _fontAsset(first));
		(_renderMode(first), _renderMode(second)) = (_renderMode(second), _renderMode(first));
		(_lineHeight(first), _lineHeight(second)) = (_lineHeight(second), _lineHeight(first));
		(_renderSize(first), _renderSize(second)) = (_renderSize(second), _renderSize(first));
		(_descentLine(first), _descentLine(second)) = (_descentLine(second), _descentLine(first));
		(_glyphs(first), _glyphs(second)) = (_glyphs(second), _glyphs(first));
		(_ellipsisWidth(first), _ellipsisWidth(second)) = (_ellipsisWidth(second), _ellipsisWidth(first));
		(_ellipsisGlyphs(first), _ellipsisGlyphs(second)) = (_ellipsisGlyphs(second), _ellipsisGlyphs(first));
		(_ellipsisText(first), _ellipsisText(second)) = (_ellipsisText(second), _ellipsisText(first));
		(_atlasDirty(first), _atlasDirty(second)) = (_atlasDirty(second), _atlasDirty(first));
	}

	/// <summary>Makes every digit as wide as the widest, so a running time does not jitter and times line up.</summary>
	public void EvenDigits(ImTextDrawer drawer)
	{
		ImTextDrawer.GlyphData[] glyphs = _glyphs(drawer);
		float widest = 0f;

		for (int digit = '0'; digit <= '9'; digit++)
		{
			widest = Mathf.Max(widest, glyphs[digit].advance);
		}

		for (int digit = '0'; digit <= '9'; digit++)
		{
			glyphs[digit].bearingX += (widest - glyphs[digit].advance) * 0.5f;
			glyphs[digit].advance = widest;
		}
	}

	private static AccessTools.FieldRef<ImTextDrawer, T> Field<T>(string name)
	{
		return AccessTools.FieldRefAccess<ImTextDrawer, T>(name);
	}
}
