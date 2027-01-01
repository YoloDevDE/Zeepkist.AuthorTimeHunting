using System;

namespace AuthorTimeHunting.Developer;

/// <summary>One picture of the Screenshot Tour: its name, what brings its UI up, and how long until all of it shows.</summary>
public class ScreenshotShot(string name, float seconds, Action show)
{
	public string Name { get; } = name;

	public float Seconds { get; } = seconds;

	public Action Show { get; } = show;
}
