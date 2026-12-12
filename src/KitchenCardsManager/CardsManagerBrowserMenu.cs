using System;
using System.Collections.Generic;
using Kitchen;
using Kitchen.Modules;
using KitchenCardsManager.Patches;
using KitchenLib;
using UnityEngine;

namespace KitchenCardsManager;

internal sealed class CardsManagerBrowserMenu : KLMenu<MenuAction>
{
	private CardBrowserView _view;

	private readonly bool _openCurrentRun;

	public override bool RequiresBackingPanel { get; protected set; }

	public override bool HideOtherElements { get; protected set; }

	public CardsManagerBrowserMenu(Transform container, ModuleList moduleList)
		: this(container, moduleList, openCurrentRun: false)
	{
	}

	internal CardsManagerBrowserMenu(Transform container, ModuleList moduleList, bool openCurrentRun)
		: base(container, moduleList)
	{
		_openCurrentRun = openCurrentRun;
	}

	public override void Setup(int player_id)
	{
		ModuleList.Clear();
		CardScrollerElement cardScrollerElement = ModuleDirectory.Add<CardScrollerElement>(Container, Vector2.zero);
		_view = CardScrollerElement_Patch.Attach(cardScrollerElement, player_id);
		HideOtherElements = _view.HasHints;
		_view.OpenResult = delegate
		{
			BrowserOptions.ForPlayer(player_id).ResultRequested = false;
			RequestSubMenu(typeof(CardsManagerBrowserResultMenu));
		};
		cardScrollerElement.SetCardList(GameInfo.AllCurrentCards);
		if (_openCurrentRun)
		{
			_view.ShowCurrentRun();
		}
		ModuleList.AddModule(cardScrollerElement, Vector2.zero);
	}

	public override void TearDown()
	{
		HideOtherElements = false;
		_view?.Release();
		_view = null;
		base.TearDown();
	}

	public override void CreateSubmenus(ref Dictionary<Type, Menu<MenuAction>> menus)
	{
		if (!menus.ContainsKey(typeof(CardsManagerBrowserResultMenu)))
		{
			menus.Add(typeof(CardsManagerBrowserResultMenu), new CardsManagerBrowserResultMenu(Container, ModuleList));
		}
	}
}
