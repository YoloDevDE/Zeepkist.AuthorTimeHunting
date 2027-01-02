using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AuthorTimeHunting.Community;

/// <summary>What the server message carries only for a new host, who runs the hunt on from it.</summary>
public class HuntProgress
{
	private const int _fields = 5;

	public int LevelsPlayed { get; set; }

	public int Broken { get; set; }

	/// <summary>What time gains and skip penalties did to the clock so far.</summary>
	public int ClockChangeMs { get; set; }

	/// <summary>The hunt's time played as the level being raced started.</summary>
	public int LevelStartedMs { get; set; }

	/// <summary>Whether the level being raced has paid its time gain.</summary>
	public bool BonusPaid { get; set; }

	/// <summary>Where the levels the lobby took sit on the hunt's own playlist. Empty on random levels.</summary>
	public List<int> Taken { get; set; } = [];

	/// <summary>The progress <paramref name="text" /> holds, or null when it is incomplete.</summary>
	public static HuntProgress Read(string text)
	{
		List<int> numbers = text.Split(' ').Select(number => int.Parse(number, CultureInfo.InvariantCulture)).ToList();

		if (numbers.Count < _fields)
		{
			return null;
		}

		return new HuntProgress
		{
			LevelsPlayed = numbers[0],
			Broken = numbers[1],
			ClockChangeMs = numbers[2],
			LevelStartedMs = numbers[3],
			BonusPaid = numbers[4] == 1,
			Taken = numbers.Skip(_fields).ToList(),
		};
	}

	/// <summary>"12 1 -300000 754000 0 3 5": the numbers in the order of the properties, the taken levels last.</summary>
	public string Write()
	{
		int[] numbers = [LevelsPlayed, Broken, ClockChangeMs, LevelStartedMs, BonusPaid ? 1 : 0, .. Taken];

		return string.Join(" ", numbers.Select(number => number.ToString(CultureInfo.InvariantCulture)));
	}
}
