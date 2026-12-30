namespace AuthorTimeHunting.Duel;

/// <summary>A message as it came in, with who sent it.</summary>
public class DuelLetter(ulong from, string text)
{
	public ulong From { get; } = from;

	public string Text { get; } = text;
}
