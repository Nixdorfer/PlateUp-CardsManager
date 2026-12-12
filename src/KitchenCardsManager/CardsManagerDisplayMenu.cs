using Kitchen.Modules;
using UnityEngine;

namespace KitchenCardsManager;

internal sealed class CardsManagerDisplayMenu : CardsManagerLocalizedMenu
{
	internal CardsManagerDisplayMenu(Transform container, ModuleList moduleList)
		: base(container, moduleList)
	{
	}

	protected override void BuildMenu()
	{
		AddLabel(CMText.Get("display"));
		Setting("dish.grouping", "dishCardsGrouping", new int[2] { 0, 1 }, CardsManagerLocalizedMenu.Labels("default", "dish.bytype"));
		Back();
	}
}
