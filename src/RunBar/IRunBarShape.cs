using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.RunBar;

/// <summary>A layout of the Hunt Bar: how much room it needs, where it stands and what goes where on it.</summary>
public interface IRunBarShape
{
	void Draw(ImGui gui, ImRect rect, RunBarFrame frame);

	/// <summary>How much room it takes with the Hunt Controls all the way out, so nothing has to move when they come.</summary>
	Vector2 Footprint(ImGui gui, RunBarFrame frame);

	/// <summary>Where it stands on the screen with all that is out.</summary>
	ImRect Place(ImGui gui, RunBarFrame frame);
}
