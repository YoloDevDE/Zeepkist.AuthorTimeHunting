namespace AuthorTimeHunting.UI.Hud;

/// <summary>Which checkpoints the splits list, as the first button beside them steps through them.</summary>
public enum SplitRowMode
{
	/// <summary>Every checkpoint, seven at a time around the car, and the finish.</summary>
	All,

	/// <summary>Only the checkpoint driven last, the one being driven at and the next.</summary>
	Adjacent,

	/// <summary>Only the checkpoints this attempt has driven, and the finish once it is through.</summary>
	Driven,

	/// <summary>Only the checkpoint driven last, big.</summary>
	Last,

	None
}
