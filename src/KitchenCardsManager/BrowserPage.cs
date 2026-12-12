using System.Collections.Generic;

namespace KitchenCardsManager;

internal sealed class BrowserPage
{
	internal string Key;

	internal string Label;

	internal bool IsCurrentRun;

	internal readonly List<BrowserRow> Rows = new List<BrowserRow>();

	internal int SelectedRow;
}
