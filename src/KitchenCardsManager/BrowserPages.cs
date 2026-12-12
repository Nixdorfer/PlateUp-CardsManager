using System;
using System.Collections.Generic;
using System.Linq;
using KitchenCardsManager.Helpers;
using KitchenData;

namespace KitchenCardsManager;

internal sealed class BrowserPages
{
	private sealed class Selection
	{
		internal string Row;

		internal int Id;

		internal readonly Dictionary<string, int> Cards = new Dictionary<string, int>(StringComparer.Ordinal);
	}

	private const string Vanilla = "vanilla";

	private readonly Dictionary<string, Selection> _selections = new Dictionary<string, Selection>(StringComparer.Ordinal);

	private int _current;

	internal readonly List<BrowserPage> All = new List<BrowserPage>
	{
		new BrowserPage
		{
			Key = "vanilla",
			Label = "Vanilla"
		}
	};

	internal BrowserPage Current => All[_current];

	internal void Rebuild(IEnumerable<int> activeIds, IEnumerable<ICard> currentCards, bool inRestaurant)
	{
		BrowserPage browserPage = new BrowserPage
		{
			Key = "vanilla",
			Label = CMText.Choose("Vanilla", "原版卡片")
		};
		BrowserPage browserPage2 = new BrowserPage
		{
			Key = "modded",
			Label = CMText.Choose("Other mod cards", "其余模组卡片")
		};
		BrowserPage browserPage3 = new BrowserPage
		{
			Key = "current",
			Label = CMText.Get("current"),
			IsCurrentRun = true
		};
		List<BrowserPage> list = new List<BrowserPage>();
		HashSet<int> hashSet = new HashSet<int>();
		foreach (CardsManagerUtil.UnlockPageData registeredPage in CardsManagerUtil.GetRegisteredPages())
		{
			string text = "page:" + registeredPage.Name;
			BrowserPage browserPage4 = new BrowserPage
			{
				Key = text,
				Label = CMText.Escape(registeredPage.Name)
			};
			foreach (KeyValuePair<int, List<Unlock>> item in registeredPage.Rows.OrderBy((KeyValuePair<int, List<Unlock>> row) => row.Key))
			{
				registeredPage.Order.TryGetValue(item.Key, out var order);
				foreach (int item2 in from i in Enumerable.Range(0, item.Value.Count)
					orderby (order != null && i < order.Count) ? order[i] : 0
					select i)
				{
					Unlock unlock = item.Value[item2];
					if (UnlockHelpers.IsDisplayableUnlock(unlock))
					{
						hashSet.Add(unlock.ID);
						Add(browserPage4, new BrowserEntry
						{
							Card = unlock,
							Source = text,
							Group = text + ":" + item.Key,
							Label = browserPage4.Label + " / " + CMText.Choose("Group ", "分组 ") + item.Key
						});
					}
				}
			}
			list.Add(browserPage4);
		}
		HashSet<int> hashSet2 = new HashSet<int>(activeIds ?? Enumerable.Empty<int>());
		foreach (Unlock item3 in UnlockHelpers.GetDisplayUnlocksEnumerable())
		{
			string modName;
			bool flag = UnlockHelpers.IsModded(item3, out modName);
			BrowserEntry entry = new BrowserEntry
			{
				Card = item3,
				Source = (flag ? ("mod:" + modName) : "vanilla"),
				Group = UnlockHelpers.GetCardGroup(item3),
				Label = (flag ? CMText.Escape(modName) : CMText.Choose("Vanilla", "原版")) + " / " + TypeLabel(item3)
			};
			if (!flag)
			{
				Add(browserPage, entry);
			}
			else if (!hashSet.Contains(item3.ID))
			{
				Add(browserPage2, entry);
			}
			if (inRestaurant && hashSet2.Contains(item3.ID))
			{
				Add(browserPage3, entry);
			}
		}
		if (inRestaurant && currentCards != null)
		{
			foreach (ICard currentCard in currentCards)
			{
				if (currentCard != null && !(currentCard is Unlock))
				{
					Add(browserPage3, new BrowserEntry
					{
						Card = currentCard,
						Source = "current",
						Group = "current:readonly",
						Label = CMText.Choose("Current cards (view only)", "本局卡片（仅查看）")
					});
				}
			}
		}
		Replace(ComposePages(browserPage, list, browserPage2, browserPage3, inRestaurant));
	}

	private static List<BrowserPage> ComposePages(BrowserPage vanilla, IEnumerable<BrowserPage> registered, BrowserPage mods, BrowserPage current, bool inRestaurant)
	{
		List<BrowserPage> list = new List<BrowserPage> { vanilla };
		list.AddRange(registered);
		if (mods.Rows.Count > 0)
		{
			list.Add(mods);
		}
		if (inRestaurant && current.Rows.Count > 0)
		{
			list.Add(current);
		}
		return list;
	}

	private static void Add(BrowserPage page, BrowserEntry entry)
	{
		BrowserRow browserRow = page.Rows.Find((BrowserRow candidate) => candidate.Key == entry.Group);
		if (browserRow == null)
		{
			browserRow = new BrowserRow
			{
				Key = entry.Group,
				Label = entry.Label
			};
			page.Rows.Add(browserRow);
		}
		if (!browserRow.Cards.Any((BrowserEntry card) => card.Id == entry.Id))
		{
			browserRow.Cards.Add(entry);
		}
	}

	private void Replace(List<BrowserPage> pages)
	{
		SaveSelection();
		string selectedPage = Current.Key;
		All.Clear();
		All.AddRange(pages);
		_current = Math.Max(0, All.FindIndex((BrowserPage page) => page.Key == selectedPage));
		foreach (BrowserPage item in All)
		{
			if (!_selections.TryGetValue(item.Key, out var selection))
			{
				continue;
			}
			foreach (BrowserRow row in item.Rows)
			{
				if (selection.Cards.TryGetValue(row.Key, out var id))
				{
					row.Selected = Math.Max(0, row.Cards.FindIndex((BrowserEntry card) => card.Id == id));
				}
			}
			int num = item.Rows.FindIndex((BrowserRow row) => row.Key == selection.Row);
			if (num >= 0)
			{
				item.SelectedRow = num;
				int num2 = item.Rows[num].Cards.FindIndex((BrowserEntry card) => card.Id == selection.Id);
				if (num2 >= 0)
				{
					item.Rows[num].Selected = num2;
					continue;
				}
			}
			for (int num3 = 0; num3 < item.Rows.Count; num3++)
			{
				int num4 = item.Rows[num3].Cards.FindIndex((BrowserEntry card) => card.Id == selection.Id);
				if (num4 >= 0)
				{
					item.SelectedRow = num3;
					item.Rows[num3].Selected = num4;
					break;
				}
			}
		}
	}

	internal void SaveSelection()
	{
		foreach (BrowserPage item in All)
		{
			if (item.Rows.Count == 0)
			{
				continue;
			}
			item.SelectedRow = Clamp(item.SelectedRow, item.Rows.Count);
			if (!_selections.TryGetValue(item.Key, out var value))
			{
				value = new Selection();
				_selections.Add(item.Key, value);
			}
			foreach (BrowserRow row in item.Rows)
			{
				if (row.Cards.Count != 0)
				{
					row.Selected = Clamp(row.Selected, row.Cards.Count);
					value.Cards[row.Key] = row.Cards[row.Selected].Id;
				}
			}
			BrowserRow browserRow = item.Rows[item.SelectedRow];
			value.Row = browserRow.Key;
			if (browserRow.Cards.Count > 0)
			{
				value.Id = browserRow.Cards[browserRow.Selected].Id;
			}
		}
	}

	internal bool SelectCurrentRun()
	{
		int num = All.FindIndex((BrowserPage page) => page.IsCurrentRun);
		if (num < 0)
		{
			return false;
		}
		SaveSelection();
		_current = num;
		return true;
	}

	internal bool Next()
	{
		if (All.Count == 1)
		{
			return false;
		}
		SaveSelection();
		_current = (_current + 1) % All.Count;
		return true;
	}

	internal bool Move(int direction)
	{
		BrowserPage current = Current;
		if (current.Rows.Count == 0)
		{
			return false;
		}
		current.SelectedRow = Clamp(current.SelectedRow, current.Rows.Count);
		switch (direction)
		{
		case -1:
		case 1:
		{
			BrowserRow browserRow = current.Rows[current.SelectedRow];
			if (browserRow.Cards.Count == 0)
			{
				return false;
			}
			int num2 = Clamp(browserRow.Selected + direction, browserRow.Cards.Count);
			if (num2 == browserRow.Selected)
			{
				return false;
			}
			browserRow.Selected = num2;
			break;
		}
		case -2:
		case 2:
		{
			int num = Clamp(current.SelectedRow + ((direction > 0) ? 1 : (-1)), current.Rows.Count);
			if (num == current.SelectedRow)
			{
				return false;
			}
			current.SelectedRow = num;
			break;
		}
		default:
			return false;
		}
		SaveSelection();
		return true;
	}

	private static int Clamp(int value, int count)
	{
		return Math.Max(0, Math.Min(value, count - 1));
	}

	private static string TypeLabel(Unlock card)
	{
		if (card is Dish dish)
		{
			if (Main.PrefManager == null || Main.PrefManager.Get<int>("dishCardsGrouping") != 1)
			{
				return CMText.Choose("Dishes", "菜品");
			}
			return dish.Type.ToString() switch
			{
				"Base" => CMText.Choose("Base dishes", "基础菜品"), 
				"Main" => CMText.Choose("Main dishes", "主菜"), 
				"Extra" => CMText.Choose("Ingredients", "配料"), 
				"Side" => CMText.Choose("Sides", "配菜"), 
				"Starter" => CMText.Choose("Starters", "前菜"), 
				"Dessert" => CMText.Choose("Desserts", "甜点"), 
				_ => CMText.Choose("Dishes", "菜品"), 
			};
		}
		return card.CardType switch
		{
			CardType.Heat => CMText.Get("heat"), 
			CardType.Chill => CMText.Get("chill"), 
			CardType.FranchiseTier => CMText.Choose("Franchise", "连锁店"), 
			CardType.ThemeUnlock => CMText.Choose("Themes", "主题"), 
			_ => CMText.Choose("Effects", "效果卡"), 
		};
	}
}
