using System.Collections.Generic;

namespace AuthorTimeHunting.UI.Views;

/// <summary>A titled group of label/value rows: one card on the run report.</summary>
public class ReportSection
{
	public ReportSection(string title, IReadOnlyList<ReportRow> rows)
	{
		Title = title;
		Rows = rows;
	}

	public string Title { get; }

	public IReadOnlyList<ReportRow> Rows { get; }
}
