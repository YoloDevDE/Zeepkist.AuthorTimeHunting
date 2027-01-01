using System;
using System.Text;

namespace AuthorTimeHunting.Link;

/// <summary>One message that went out or came in, as the Network Log keeps it.</summary>
public class LinkPacket(bool isOut, string channel, string who, string text)
{
	public DateTime At { get; } = DateTime.UtcNow;

	public bool IsOut { get; } = isOut;

	/// <summary>What the line is for: "Hunt", "Duel" or "Server".</summary>
	public string Channel { get; } = channel;

	/// <summary>Who it went to or came from.</summary>
	public string Who { get; } = who;

	public string Text { get; } = text;

	public int Bytes { get; } = Encoding.UTF8.GetByteCount(text);

	/// <summary>What it says in a few words, made out the first time it is shown.</summary>
	public string Title { get; set; }
}
