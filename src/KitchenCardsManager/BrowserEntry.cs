using KitchenData;

namespace KitchenCardsManager;

internal sealed class BrowserEntry
{
	internal ICard Card;

	internal string Source;

	internal string Group;

	internal string Label;

	internal Unlock Unlock => Card as Unlock;

	internal int Id => Card.CardID;
}
