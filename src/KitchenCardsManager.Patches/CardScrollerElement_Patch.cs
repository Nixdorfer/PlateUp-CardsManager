using System.Collections.Generic;
using Controllers;
using HarmonyLib;
using Kitchen.Modules;
using KitchenData;
using UnityEngine;

namespace KitchenCardsManager.Patches;

[HarmonyPatch]
internal static class CardScrollerElement_Patch
{
	private static readonly Dictionary<CardScrollerElement, CardBrowserView> Views = new Dictionary<CardScrollerElement, CardBrowserView>();

	internal static bool MenuOpenedFromModPreferences;

	internal static int ViewsRevision { get; private set; }

	internal static bool IsGrabDown => false;

	internal static bool IsReadyDown => false;

	internal static bool IsStopMovingDown => false;

	internal static CardBrowserView Attach(CardScrollerElement element, int player)
	{
		if (Views.TryGetValue(element, out var value))
		{
			value.Release();
			Object.Destroy(value);
		}
		CardBrowserView cardBrowserView = element.gameObject.AddComponent<CardBrowserView>();
		Views[element] = cardBrowserView;
		try
		{
			cardBrowserView.Initialise(element, player);
			return cardBrowserView;
		}
		catch
		{
			cardBrowserView.Release();
			Object.Destroy(cardBrowserView);
			throw;
		}
	}

	internal static void Detach(CardScrollerElement element)
	{
		if ((object)element != null)
		{
			Views.Remove(element);
		}
	}

	internal static void InvalidateViews()
	{
		ViewsRevision++;
	}

	internal static bool TryHandlePassiveInput(IModule selected, InputState state)
	{
		if (!(selected is CardScrollerElement cardScrollerElement) || cardScrollerElement == null || !cardScrollerElement.isActiveAndEnabled || !Views.TryGetValue(cardScrollerElement, out var value) || value == null || !value.isActiveAndEnabled)
		{
			return false;
		}
		return value.Handle(state);
	}

	[HarmonyPatch(typeof(CardScrollerElement), "SetCardList")]
	[HarmonyPrefix]
	private static bool SetCardList(CardScrollerElement __instance, List<ICard> cards, ref List<ICard> ___Cards, ref int ___Index)
	{
		if (!Views.TryGetValue(__instance, out var value))
		{
			return true;
		}
		___Cards = cards ?? new List<ICard>();
		___Index = 0;
		value.Rebuild();
		return false;
	}

	[HarmonyPatch(typeof(CardScrollerElement), "SetIndex")]
	[HarmonyPrefix]
	private static bool SetIndex(CardScrollerElement __instance)
	{
		if (!Views.TryGetValue(__instance, out var value))
		{
			return true;
		}
		value.Draw();
		return false;
	}

	[HarmonyPatch(typeof(CardScrollerElement), "HandleInteraction")]
	[HarmonyPrefix]
	private static bool HandleInteraction(CardScrollerElement __instance, InputState state, ref bool __result)
	{
		if (!Views.TryGetValue(__instance, out var value))
		{
			return true;
		}
		__result = value.Handle(state);
		return false;
	}
}
