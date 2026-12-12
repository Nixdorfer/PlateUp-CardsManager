using Kitchen.Modules;
using UnityEngine;

namespace KitchenCardsManager;

internal sealed class CardsManagerControlsMenu : CardsManagerLocalizedMenu
{
	internal CardsManagerControlsMenu(Transform container, ModuleList moduleList)
		: base(container, moduleList)
	{
	}

	protected override void BuildMenu()
	{
		AddLabel(CMText.Get("controls"));
		float[] array = new float[10] { 0.5f, 1f, 1.5f, 2f, 2.5f, 3f, 3.5f, 4f, 4.5f, 5f };
		string[] array2 = new string[array.Length];
		for (int i = 0; i < array.Length; i++)
		{
			array2[i] = ((array[i] == 1f) ? CMText.Get("second") : CMText.Get("seconds", array[i]));
		}
		Setting("hold.enable", "EnableDisableHoldDuration", array, array2, 2);
		Setting("hold.addremove", "AddRemoveHoldDuration", array, array2, 5);
		Setting("hold.autoadd", "AutoAddHoldDuration", array, array2, 5);
		Back();
	}
}
