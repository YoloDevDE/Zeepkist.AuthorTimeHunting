namespace AuthorTimeHunting.Sound;

/// <summary>The order the sounds stand in on the Sound settings.</summary>
public enum SoundSort
{
	/// <summary>By when they play, the way a hunt goes: the start of an attempt first, the recap late.</summary>
	Moment,

	/// <summary>By what they have to say, the most urgent first.</summary>
	Category,
	Name,
}
