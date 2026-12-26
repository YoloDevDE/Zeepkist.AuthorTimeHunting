using AuthorTimeHunting.States;

namespace AuthorTimeHunting.Community;

/// <summary>
///     A state of a Community Medal Hunt with one overridable method per game event, forwarded by
///     <see cref="CommunityController" />.
/// </summary>
public abstract class CommunityState : StateBase
{
	protected CommunityState(CommunityController controller) : base(controller)
	{
		Community = controller;
	}

	public CommunityController Community { get; }

	/// <summary>The lobby loaded <paramref name="loaded" />, at <paramref name="index" /> of its playlist.</summary>
	public virtual void OnLevelLoaded(LevelScriptableObject loaded, int index)
	{
	}

	public virtual void OnLeaderboardUpdated()
	{
	}
}
