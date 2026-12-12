using System.Collections.Generic;

namespace KitchenCardsManager;

internal sealed class BrowserRow
{
	internal string Key;

	internal string Label;

	internal readonly List<BrowserEntry> Cards = new List<BrowserEntry>();

	internal int Selected;
}
