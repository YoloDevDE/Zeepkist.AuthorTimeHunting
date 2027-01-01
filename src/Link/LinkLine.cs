using Steamworks.Data;

namespace AuthorTimeHunting.Link;

/// <summary>A direct connection that is up, with what went over it so far.</summary>
public class LinkLine(Connection connection, string who, string channel)
{
	public Connection Connection { get; } = connection;

	/// <summary>The player at the other end.</summary>
	public string Who { get; } = who;

	/// <summary>What the line is for: "Hunt" or "Duel".</summary>
	public string Channel { get; } = channel;

	public long BytesIn { get; set; }

	public long BytesOut { get; set; }

	/// <summary>The way there and back in milliseconds, as Steam measures it.</summary>
	public int Ping { get; set; }

	/// <summary>How many of the packets arrive, from 0 to 1. Below 0 while Steam does not know.</summary>
	public float Quality { get; set; } = -1f;
}
