using System;
using System.Linq;

namespace AuthorTimeHunting.Gamemodes;

/// <summary>
///     A number a rule code can carry at its end: its letters, the steps the code's words already hold, and its limit.
///     Most can also be typed into the setup.
/// </summary>
public class RuleNumber(
	string key,
	int[] steps,
	int most,
	string unit,
	Func<RunSettings, bool> counts,
	Func<RunSettings, int> read,
	Action<RunSettings, int> write
)
{
	/// <summary>The one or two letters in front of the number in a rule code, like the T of "-T47".</summary>
	public string Key { get; } = key;

	public int[] Steps { get; } = steps;

	/// <summary>The most that can be typed.</summary>
	public int Most { get; } = most;

	/// <summary>How to type a number of your own, for the setting's description.</summary>
	public string TypeHint { get; } = $"Click the number to type your own, up to {most}{unit}.";

	/// <summary>The number as a rule code adds it, or nothing while it is one of the steps or does not matter.</summary>
	public string CodePart(RunSettings settings)
	{
		int value = read(settings);

		return value <= 0 || !counts(settings) || Steps.Contains(value) ? "" : $"-{Key}{value}";
	}

	/// <summary>Puts the number into the rules. False when it is out of range.</summary>
	public bool Take(RunSettings settings, int value)
	{
		if (value < 1 || value > Most)
		{
			return false;
		}

		write(settings, value);

		return true;
	}
}
