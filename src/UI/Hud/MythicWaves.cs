namespace AuthorTimeHunting.UI.Hud;

/// <summary>The Mythic reveal's music as raw samples, part by part, made off the main thread before it is needed.</summary>
public class MythicWaves
{
	public MythicWaves(float[] pedal, float[] brass, float[] choir, float[] left, float[] right, float[] climax)
	{
		Pedal = pedal;
		Brass = brass;
		Choir = choir;
		Left = left;
		Right = right;
		Climax = climax;
	}

	public float[] Pedal { get; }

	public float[] Brass { get; }

	public float[] Choir { get; }

	/// <summary>The timpani played on the left, and the ones on the right.</summary>
	public float[] Left { get; }

	public float[] Right { get; }

	/// <summary>The rolls, hits and cymbal crashes of the climax and the finale.</summary>
	public float[] Climax { get; }
}
