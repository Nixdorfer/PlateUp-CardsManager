using System;
using Controllers;
using HarmonyLib;
using Kitchen;
using Kitchen.Modules;
using UnityEngine;

namespace KitchenCardsManager.Patches;

[HarmonyPatch(typeof(MainMenuView), "TakeInput")]
internal static class MainMenuViewInput_Patch
{
	[HarmonyPrefix]
	private static bool ForwardPassiveInput(MainMenuView __instance, int player_id, InputState state, MainMenuState ___State, bool ___IsDismissed, int ___ActivePlayer, ModuleList ___ModuleList, Type ___TransitionToMenu, MenuAction ___PostAnimationAction, ref InputConsumerState __result)
	{
		if (!ShouldForwardPassive(state, ___State, ___IsDismissed, ___TransitionToMenu != null || ___PostAnimationAction.Action != MainMenuAction.Null, ___ActivePlayer, player_id) || __instance == null || !__instance.isActiveAndEnabled || !Application.isFocused)
		{
			return true;
		}
		if (!CardScrollerElement_Patch.TryHandlePassiveInput(___ModuleList?.Selected?.Module, state))
		{
			return true;
		}
		__result = InputConsumerState.Consumed;
		return false;
	}

	internal static bool ShouldForwardPassive(InputState state, MainMenuState menuState, bool isDismissed, bool isTransitioning, int activePlayer, int inputPlayer)
	{
		if (!state.IsAnyButtonHeldOrPressed && menuState == MainMenuState.Menu && !isDismissed && !isTransitioning && activePlayer == inputPlayer && IsPassive(state.GrabAction) && IsPassive(state.StopMoving))
		{
			return IsPassive(state.SecondaryAction1);
		}
		return false;
	}

	private static bool IsPassive(ButtonState state)
	{
		if (state != ButtonState.Up)
		{
			return state == ButtonState.Released;
		}
		return true;
	}
}
