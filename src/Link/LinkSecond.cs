namespace AuthorTimeHunting.Link;

/// <summary>What one second carried: the bytes in and out, and the slowest line's ping.</summary>
public class LinkSecond
{
	public int BytesIn { get; set; }

	public int BytesOut { get; set; }

	public int Ping { get; set; }
}
