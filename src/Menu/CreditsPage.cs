using AuthorTimeHunting.UI.Toolkit;
using AuthorTimeHunting.Util;
using Imui.Controls;
using Imui.Core;
using UnityEngine;

namespace AuthorTimeHunting.Menu;

/// <summary>
///     The ATH Menu's Credits page: who made Zeepkist, where the icons, the font, the sounds and the code the mod
///     stands on come from, how the mod was made, and that none of its pictures are AI-generated.
/// </summary>
public static class CreditsPage
{
	private const float _headingRows = 1.4f;

	private const string _madeWithAi =
		"Author Time Hunting is developed with the help of Claude, an AI by Anthropic. In software development it has " +
		"become normal for a developer to orchestrate AI rather than type every line by hand: the ideas, the " +
		"decisions, the design and the testing stay with the developer. The difference between someone who codes " +
		"and someone who does not still shows.";

	private const string _noAiArt =
		"Not a single picture, icon or graphic in this mod is AI-generated. All of it was made by people.";

	public static void Draw(ImGui gui)
	{
		Heading(gui, "ZEEPKIST");
		UiWidgets.BeginLines(gui);
		Line(gui, "Developer", "Yannic Geurts, Steelpan Interactive");
		Line(gui, "Music and Sound Effects", "Duncan Steven (@duncsteven)");
		Line(gui, "Audio Engine", "FMOD Studio by Firelight Technologies Pty Ltd.");
		gui.EndTable();

		Heading(gui, "ICONS AND PICTURES");
		UiWidgets.BeginLines(gui);
		Line(gui, "ATH Thumbnail", "justMaki");
		Line(gui, "Menu background", "Yannic Geurts");
		Line(gui, "World Record medal", "Zeepkist's secret medal, given by Yannic Geurts");
		Line(gui, "Survival medal", "Akane's medal, made by Yannic Geurts, recolored");
		Line(gui, "Game Icons", "Kenney (kenney.nl), CC0");
		Line(gui, "Input Prompts", "Kenney (kenney.nl), CC0");
		Line(gui, "Bootstrap Icons", "The Bootstrap Authors (icons.getbootstrap.com), MIT");
		Line(gui, "Noto Emoji", "Google, SIL Open Font License 1.1: the hands of the no hands sign, the cat and the paws");
		Line(gui, "Barlow font", "The Barlow Project Authors, SIL Open Font License 1.1");
		gui.EndTable();

		Heading(gui, "SOUNDS");
		UiWidgets.BeginLines(gui);
		Line(gui, "Countdown beep", "Countdown Start by stomachache (freesound.org), CC0");
		Line(gui, "War horn", "war horn by adharca (freesound.org), CC0");
		gui.EndTable();

		Heading(gui, "BUILT ON");
		UiWidgets.BeginLines(gui);
		Line(gui, "BepInEx", "The mod loader, LGPL 2.1");
		Line(gui, "HarmonyX", "Hooks into the game, MIT");
		Line(gui, "ZeepSDK", "Zeepkist's modding kit, by Thundernerd, MIT");
		Line(gui, "Imui", "Every window and button of the mod");
		Line(gui, "GTR", "Records and world records, by Thundernerd and Akane, at graphql.zeepki.st");
		Line(gui, "GraphQL.Client", "Talks to GTR, MIT");
		Line(gui, "Newtonsoft.Json", "Reads and writes the data, MIT");
		Line(gui, "System.Reactive", "Comes with GraphQL.Client, by the .NET Foundation, MIT");
		Line(gui, "WebSockets.Client.Managed", "Comes with GraphQL.Client, by Matthew Little, MIT");
		Line(gui, ".NET libraries", "System.Memory, System.IO.Hashing and more, by Microsoft, MIT");
		Line(gui, "Fody and Costura", "Pack the mod into one file, MIT");
		Line(gui, "MinVer", "Gives each build its version, Apache 2.0");
		Line(gui, "Zeepkist.GameLibs", "The game's code to build against, by Thundernerd");
		gui.EndTable();

		Heading(gui, "MADE WITH THE HELP OF AI");
		UiText.Paragraph(gui, _madeWithAi, Color.Style.Text.Default);

		Heading(gui, "NO AI ART");
		UiText.Paragraph(gui, _noAiArt, Color.Style.Text.Default);
	}

	private static void Heading(ImGui gui, string text)
	{
		gui.AddSpacing();
		UiWidgets.Heading(gui, UiMetrics.Row(gui, _headingRows), text);
	}

	private static void Line(ImGui gui, string name, string source)
	{
		UiWidgets.Line(gui, name, source, Color.Style.Text.Default);
	}
}
