using System;
using System.Collections.Generic;
using HarmonyLib;
using Kitchen;
using Kitchen.Modules;
using UnityEngine;

namespace KitchenCardsManager.Patches;

[HarmonyPatch(typeof(PlayerPauseView), "SetupMenus")]
internal static class ActiveCardsMenu_Patch
{
	[HarmonyPostfix]
	[HarmonyPriority(0)]
	private static void RegisterCurrentCardsMenu(Dictionary<Type, Menu<MenuAction>> ___Menus, Transform ___ButtonContainer, ModuleList ___ModuleList)
	{
		if (___Menus.TryGetValue(typeof(CardListMenu), out var value) && CanReplaceMenu(GameInfo.CurrentScene, value?.GetType()))
		{
			CardsManagerBrowserMenu cardsManagerBrowserMenu = new CardsManagerBrowserMenu(___ButtonContainer, ___ModuleList, openCurrentRun: true);
			cardsManagerBrowserMenu.CreateSubmenus(ref ___Menus);
			___Menus[typeof(CardListMenu)] = cardsManagerBrowserMenu;
		}
	}

	internal static bool CanReplaceMenu(SceneType scene, Type menuType)
	{
		if (scene == SceneType.Kitchen)
		{
			return menuType == typeof(CardListMenu);
		}
		return false;
	}
}
