namespace AuthorTimeHunting.Duel;

/// <summary>Whether two players' versions of ATH can duel. Another version may mean other rules by the same code.</summary>
public static class DuelVersion
{
	/// <summary>What every Debug build calls itself.</summary>
	private const string _development = "100.0.0";

	/// <summary>The same version, or a Debug build on either side, which duels with everyone.</summary>
	public static bool Fits(string own, string other)
	{
		return own == other || own == _development || other == _development;
	}
}
