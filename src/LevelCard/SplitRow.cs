namespace AuthorTimeHunting.LevelCard;

/// <summary>
///     One line of the split list, already written out: this attempt's numbers, and beside each the one it is
///     measured against. A checkpoint not reached yet is still a row, so the list does not shift while it is read.
/// </summary>
public readonly struct SplitRow
{
	public SplitRow(
		string label,
		string time,
		string referenceTime,
		string delta,
		SplitPace pace,
		string speed,
		string referenceSpeed,
		string speedDelta,
		SplitPace speedPace,
		bool live
	)
	{
		Label = label;
		Time = time;
		ReferenceTime = referenceTime;
		Delta = delta;
		Pace = pace;
		Speed = speed;
		ReferenceSpeed = referenceSpeed;
		SpeedDelta = speedDelta;
		SpeedPace = speedPace;
		Live = live;
	}

	public string Label { get; }

	/// <summary>This attempt's time there, or a placeholder while it has not got there.</summary>
	public string Time { get; }

	/// <summary>The time to beat there, or empty where nobody has driven it yet.</summary>
	public string ReferenceTime { get; }

	/// <summary>The signed seconds between this attempt and the time to beat, or empty where there is no answer.</summary>
	public string Delta { get; }

	public SplitPace Pace { get; }

	public string Speed { get; }

	public string ReferenceSpeed { get; }

	/// <summary>The signed km/h between this attempt and the speed to beat, or empty where there is no answer.</summary>
	public string SpeedDelta { get; }

	public SplitPace SpeedPace { get; }

	/// <summary>The checkpoint being driven towards right now, its time still counting.</summary>
	public bool Live { get; }
}
