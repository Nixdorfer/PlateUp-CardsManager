using System;
using System.Collections.Generic;
using Kitchen;
using Kitchen.Modules;
using KitchenCardsManager.Helpers;
using UnityEngine;

namespace KitchenCardsManager;

internal sealed class CardsManagerSettingsMenu : CardsManagerLocalizedMenu
{
	internal CardsManagerSettingsMenu(Transform container, ModuleList moduleList)
		: base(container, moduleList)
	{
	}

	protected override void BuildMenu()
	{
		AddLabel("Cards Manager 1.5.5.1");
		Setting("language", "Language", new string[3] { "auto", "zh-CN", "en" }, new string[3]
		{
			CMText.Get("language.auto"),
			"简体中文",
			"English"
		}, 0, redraw: true);
		Setting("mode", "Mode", new int[3] { 0, 1, 2 }, CardsManagerLocalizedMenu.Labels("mode.vanilla", "mode.blacklist", "mode.whitelist"), 1, redraw: true);
		AddInfo(CMText.Get(Main.PrefManager.Get<int>("Mode") switch
		{
			2 => "mode.whitelist.help", 
			1 => "mode.blacklist.help", 
			_ => "mode.vanilla.help", 
		}));
		string warning = TurboModeResolver.Warning;
		if (!string.IsNullOrEmpty(warning))
		{
			AddInfo(warning);
		}
		AddSubmenuButton(CMText.Get("cards.open"), typeof(CardsManagerBrowserMenu));
		AddSubmenuButton(CMText.Choose("Last operation details", "上次操作详情"), typeof(CardsManagerBrowserResultMenu));
		AddSubmenuButton(CMText.Get("rules"), typeof(CardsManagerRulesMenu));
		AddSubmenuButton(CMText.Get("controls"), typeof(CardsManagerControlsMenu));
		AddSubmenuButton(CMText.Get("display"), typeof(CardsManagerDisplayMenu));
		AddSubmenuButton(CMText.Get("cards.reset"), typeof(CardsManagerResetMenu));
		Back();
	}

	public override void CreateSubmenus(ref Dictionary<Type, Menu<MenuAction>> menus)
	{
		RegisterSubmenu(ref menus, () => new CardsManagerBrowserMenu(Container, ModuleList));
		RegisterSubmenu(ref menus, () => new CardsManagerRulesMenu(Container, ModuleList));
		RegisterSubmenu(ref menus, () => new CardsManagerControlsMenu(Container, ModuleList));
		RegisterSubmenu(ref menus, () => new CardsManagerDisplayMenu(Container, ModuleList));
		RegisterSubmenu(ref menus, () => new CardsManagerResetMenu(Container, ModuleList));
	}
}
