using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Kitchen;
using KitchenCardsManager.Helpers;
using KitchenData;
using UnityEngine;

namespace KitchenCardsManager;

/// <summary>
/// In-game self-test, only active when the game is started with <c>--cardsmgr-selftest</c>.
/// Once card data is loaded (HQ is enough; a restaurant additionally covers "In this run"),
/// it drives the cards window programmatically, writes one PASS / FAIL / SKIP line per check to
/// D:/Proj/PlateUp/_test/CardsManager/result.txt, saves offscreen screenshots next to it and
/// ends with "SELFTEST DONE". Every preference it changes is put back.
/// </summary>
internal sealed class SelfTest : MonoBehaviour
{
	internal const string Argument = "--cardsmgr-selftest";

	private const string OutputDirectory = "D:/Proj/PlateUp/_test/CardsManager";

	private string _resultPath;

	private int _passed;

	private int _failed;

	internal static void StartIfRequested()
	{
		string[] args;
		try
		{
			args = Environment.GetCommandLineArgs();
		}
		catch (Exception)
		{
			return;
		}
		if (args.Any((string a) => string.Equals(a, Argument, StringComparison.OrdinalIgnoreCase)))
		{
			GameObject gameObject = new GameObject("Cards Manager self-test");
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			gameObject.AddComponent<SelfTest>();
		}
	}

	private void Log(string line)
	{
		Main.LogInfo("[selftest] " + line);
		try
		{
			File.AppendAllText(_resultPath, line + "\r\n");
		}
		catch (Exception ex)
		{
			Main.LogError("Self-test log failed: " + ex.Message);
		}
	}

	private void Check(string name, bool ok, string detail = "")
	{
		if (ok)
		{
			_passed++;
		}
		else
		{
			_failed++;
		}
		Log((ok ? "PASS " : "FAIL ") + name + (string.IsNullOrEmpty(detail) ? "" : (" — " + detail)));
	}

	private void Skip(string name, string reason)
	{
		Log("SKIP " + name + " — " + reason);
	}

	private void Run(string name, Func<string> test)
	{
		try
		{
			string detail = test();
			Check(name, ok: true, detail);
		}
		catch (Exception ex)
		{
			Check(name, ok: false, ex.GetType().Name + ": " + ex.Message);
		}
	}

	private static void Assert(bool condition, string message)
	{
		if (!condition)
		{
			throw new Exception(message);
		}
	}

	private static IEnumerator Frames(int count)
	{
		for (int i = 0; i < count; i++)
		{
			yield return null;
		}
	}

	private static IEnumerator Seconds(float seconds)
	{
		float end = Time.realtimeSinceStartup + seconds;
		while (Time.realtimeSinceStartup < end)
		{
			yield return null;
		}
	}

	private IEnumerator Start()
	{
		Directory.CreateDirectory(OutputDirectory);
		_resultPath = Path.Combine(OutputDirectory, "result.txt");
		File.WriteAllText(_resultPath, "");
		Log("Cards Manager " + Main.MOD_VERSION + " self-test started " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
		float deadline = Time.realtimeSinceStartup + 900f;
		while (Time.realtimeSinceStartup < deadline && !DataReady())
		{
			yield return null;
		}
		if (!DataReady())
		{
			Check("ready", ok: false, "card data / preferences never became available");
			Log("SELFTEST DONE");
			yield break;
		}
		// Let the scene settle (menus, KitchenLib registration, other mods).
		float settle = Time.realtimeSinceStartup + 8f;
		while (Time.realtimeSinceStartup < settle)
		{
			yield return null;
		}
		Log("Scene: " + GameInfo.CurrentScene + ", locale: " + Localisation.CurrentLocale + ", host: " + NetworkHelper.IsHost());
		Locale originalLocale = Localisation.CurrentLocale;
		// Run the test body, flattening nested enumerators here so an exception anywhere is
		// reported as a FAIL line instead of silently stopping the coroutine.
		Stack<IEnumerator> stack = new Stack<IEnumerator>();
		stack.Push(Body());
		while (stack.Count > 0)
		{
			IEnumerator top = stack.Peek();
			bool moved;
			try
			{
				moved = top.MoveNext();
			}
			catch (Exception ex)
			{
				Check("selftest", ok: false, "aborted: " + ex);
				break;
			}
			if (!moved)
			{
				stack.Pop();
			}
			else if (top.Current is IEnumerator nested)
			{
				stack.Push(nested);
			}
			else
			{
				yield return top.Current;
			}
		}
		Localisation.CurrentLocale = originalLocale;
		CardsModal.Close();
		Log("Summary: " + _passed + " passed, " + _failed + " failed");
		Log("SELFTEST DONE");
	}

	private static bool DataReady()
	{
		try
		{
			return GameData.Main != null && Main.PrefManager != null && GameInfo.CurrentScene != SceneType.Null && UnlockHelpers.GetDisplayUnlocksEnumerable().Any();
		}
		catch (Exception)
		{
			return false;
		}
	}

	private IEnumerator Body()
	{
		PureChecks();
		Localisation.CurrentLocale = Locale.English;
		CardsModal.Open(CardsModal.CategoryAll);
		yield return Frames(3);
		CardsModal modal = CardsModal.Instance;
		Check("modal.open", CardsModal.IsOpen && modal != null && modal.CellCount > 0, "cells=" + (modal?.CellCount ?? 0));
		if (modal == null || modal.CellCount == 0)
		{
			yield break;
		}
		List<Unlock> display = UnlockHelpers.GetDisplayUnlocksEnumerable().ToList();
		Check("catalog.count", modal.CellCount == display.Count, "window=" + modal.CellCount + ", catalog=" + display.Count);
		CategoryChecks(modal);
		yield return SearchChecks(modal);
		yield return ToggleChecks(modal);
		FavouriteChecks(modal);
		HoverChecks(modal);
		ModeChecks(modal);
		RunChecks(modal);
		yield return PictureChecks(modal);
		yield return Screenshots(modal);
		CardsModal.Close();
		yield return Frames(2);
		Check("modal.close", !CardsModal.IsOpen);
	}

	private void PureChecks()
	{
		Run("pure.classify", delegate
		{
			Assert(CardRules.Classify(CardRules.DishMain, 0, isTheme: false, isCustomer: false) == CardKind.Main, "main");
			Assert(CardRules.Classify(CardRules.DishBase, 0, isTheme: false, isCustomer: false) == CardKind.Main, "base counts as main");
			Assert(CardRules.Classify(CardRules.DishSide, 0, isTheme: false, isCustomer: false) == CardKind.Side, "side");
			Assert(CardRules.Classify(CardRules.DishStarter, 0, isTheme: false, isCustomer: false) == CardKind.Starter, "starter");
			Assert(CardRules.Classify(CardRules.DishDessert, 0, isTheme: false, isCustomer: false) == CardKind.Dessert, "dessert");
			Assert(CardRules.Classify(CardRules.DishExtra, 0, isTheme: false, isCustomer: false) == CardKind.Extra, "extra");
			Assert(CardRules.Classify(6, 0, isTheme: false, isCustomer: false) == CardKind.OtherDish, "null dish");
			Assert(CardRules.Classify(-1, CardRules.CardFranchiseTier, isTheme: false, isCustomer: false) == CardKind.Franchise, "franchise");
			Assert(CardRules.Classify(-1, CardRules.CardThemeUnlock, isTheme: true, isCustomer: false) == CardKind.Themes, "theme");
			Assert(CardRules.Classify(-1, CardRules.CardHeat, isTheme: false, isCustomer: false) == CardKind.HeatChill, "heat");
			Assert(CardRules.Classify(-1, CardRules.CardChill, isTheme: false, isCustomer: false) == CardKind.HeatChill, "chill");
			Assert(CardRules.Classify(-1, CardRules.CardHalloweenTrick, isTheme: false, isCustomer: false) == CardKind.Halloween, "halloween");
			Assert(CardRules.Classify(-1, CardRules.CardSetting, isTheme: false, isCustomer: false) == CardKind.Settings, "setting");
			Assert(CardRules.Classify(-1, CardRules.CardDefault, isTheme: false, isCustomer: true) == CardKind.Customers, "customers");
			Assert(CardRules.Classify(-1, CardRules.CardDefault, isTheme: false, isCustomer: false) == CardKind.Effects, "effects");
			Assert(CardRules.Classify(-1, CardRules.CardContract, isTheme: false, isCustomer: false) == CardKind.Other, "contract");
			return "";
		});
		Run("pure.search", delegate
		{
			string[] fields = new string[3] { "Burgers", "汉堡", "Serve burgers" };
			Assert(CardRules.MatchesSearch("", fields, 5), "empty query");
			Assert(CardRules.MatchesSearch("burg", fields, 5), "prefix");
			Assert(CardRules.MatchesSearch("BURGERS serve", fields, 5), "two words, case");
			Assert(CardRules.MatchesSearch("汉堡", fields, 5), "chinese");
			Assert(!CardRules.MatchesSearch("pizza", fields, 5), "no match");
			Assert(CardRules.MatchesSearch("12345", fields, 12345), "id");
			Assert(!CardRules.MatchesSearch("burg pizza", fields, 5), "all words required");
			return "";
		});
		Run("pure.favourites", delegate
		{
			HashSet<int> ids = CardRules.ParseIds(" 3, -7,abc,,3;12 ");
			Assert(ids.SetEquals(new int[3] { 3, -7, 12 }), "parse: " + string.Join(",", ids));
			Assert(CardRules.FormatIds(new int[4] { 12, 3, -7, 3 }) == "-7,3,12", "format");
			Assert(CardRules.ParseIds(CardRules.FormatIds(ids)).SetEquals(ids), "round trip");
			return "";
		});
		Run("pure.richtext", delegate
		{
			string text = CardRules.StripRichText("<sprite name=\"coin\"> Gain <b>5</b><br>more <style=desc>x</style>");
			Assert(text == "Gain 5\nmore x", "got '" + text + "'");
			return "";
		});
		Run("lang.resolve", delegate
		{
			Assert(CMText.ResolveChinese(Locale.ChineseSimplified), "simplified");
			Assert(CMText.ResolveChinese(Locale.ChineseTraditional), "traditional");
			Assert(!CMText.ResolveChinese(Locale.English), "english");
			return "";
		});
	}

	private void CategoryChecks(CardsModal modal)
	{
		List<string> keys = modal.CategoryKeys();
		Log("Categories: " + string.Join(", ", keys.Select((string k) => k + "=" + modal.CategoryCount(k) + (modal.IsCategoryShown(k) ? "" : "(hidden)"))));
		Run("categories.partition", delegate
		{
			int all = modal.CategoryCount(CardsModal.CategoryAll);
			int kinds = keys.Where((string k) => k.StartsWith("kind:", StringComparison.Ordinal)).Sum((string k) => modal.CategoryCount(k));
			Assert(all == modal.CellCount, "all=" + all + " cells=" + modal.CellCount);
			Assert(kinds == all, "kind categories sum " + kinds + " != all " + all);
			int enabled = modal.CategoryCount(CardsModal.CategoryEnabled);
			int disabled = modal.CategoryCount(CardsModal.CategoryDisabled);
			Assert(enabled + disabled == all, "enabled " + enabled + " + disabled " + disabled + " != " + all);
			return "all=" + all + ", enabled=" + enabled + ", disabled=" + disabled;
		});
		Run("categories.required", delegate
		{
			foreach (string key in new string[3] { CardsModal.CategoryEnabled, CardsModal.CategoryAll, CardsModal.CategoryFavourites })
			{
				Assert(modal.IsCategoryShown(key), key + " hidden");
			}
			Assert(modal.CategoryCount("kind:Main") > 0, "no mains");
			Assert(modal.CategoryCount("kind:Side") > 0, "no sides");
			Assert(modal.CategoryCount("kind:Themes") > 0, "no themes");
			Assert(modal.CategoryCount("kind:Effects") > 0, "no effects");
			foreach (string key2 in keys)
			{
				if (key2.StartsWith("kind:", StringComparison.Ordinal) && modal.CategoryCount(key2) == 0)
				{
					Assert(!modal.IsCategoryShown(key2), "empty " + key2 + " is shown");
				}
			}
			return "";
		});
		Run("categories.select", delegate
		{
			modal.TestSelectCategory("kind:Main");
			Assert(modal.SelectedCategory == "kind:Main", "selection");
			Assert(modal.VisibleCount == modal.CategoryCount("kind:Main"), "visible " + modal.VisibleCount + " != " + modal.CategoryCount("kind:Main"));
			foreach (int id in modal.VisibleIds())
			{
				UnlockHelpers.TryGetUnlock(id, out var unlock);
				Assert(unlock is Dish, id + " is not a dish");
			}
			modal.TestSelectCategory(CardsModal.CategoryAll);
			Assert(modal.VisibleCount == modal.CellCount, "all visible");
			return "mains=" + modal.CategoryCount("kind:Main");
		});
	}

	private IEnumerator SearchChecks(CardsModal modal)
	{
		Unlock dish = UnlockHelpers.GetDisplayUnlocksEnumerable().FirstOrDefault((Unlock u) => u is Dish && !string.IsNullOrWhiteSpace(u.Info?.Get(Locale.English)?.Name));
		if (dish == null)
		{
			Skip("search.name", "no dish with an English name");
		}
		else
		{
			string name = dish.Info.Get(Locale.English).Name;
			Run("search.name", delegate
			{
				modal.TestSelectCategory("kind:Side");
				modal.TestSetSearch(name);
				Assert(modal.SelectedCategory == CardsModal.CategoryAll, "searching should switch to All");
				Assert(modal.VisibleIds().Contains(dish.ID), "'" + name + "' not found");
				return "'" + name + "' -> " + modal.VisibleCount + " result(s)";
			});
			Run("search.id", delegate
			{
				modal.TestSetSearch(dish.ID.ToString(CultureInfo.InvariantCulture));
				Assert(modal.VisibleIds().Contains(dish.ID), "id not found");
				return modal.VisibleCount + " result(s)";
			});
		}
		Run("search.none", delegate
		{
			modal.TestSetSearch("zzqxj no such card");
			Assert(modal.VisibleCount == 0, modal.VisibleCount + " results");
			return "";
		});
		modal.TestSetSearch("");
		Check("search.clear", modal.VisibleCount == modal.CellCount, modal.VisibleCount + "/" + modal.CellCount);
		yield return null;
	}

	private IEnumerator ToggleChecks(CardsModal modal)
	{
		Unlock card = UnlockHelpers.GetDisplayUnlocksEnumerable().FirstOrDefault((Unlock u) => u is UnlockCard && u.IsUnlockable) ?? UnlockHelpers.GetDisplayUnlocksEnumerable().First();
		string key = card.ID.ToString(CultureInfo.InvariantCulture);
		bool before = UnlockHelpers.GetEnabledState(card);
		DateTime started = DateTime.Now.AddSeconds(-1.0);
		bool clicked = false;
		Run("toggle.enabled", delegate
		{
			Assert(modal.TestClick(card.ID), "cell not found");
			clicked = true;
			bool after = UnlockHelpers.GetEnabledState(card);
			Assert(after == !before, "state did not change");
			Assert(Main.PrefManager.Get<bool>(key) == after, "preference \"" + key + "\" not updated");
			string badges = modal.CellBadges(card.ID);
			Assert(badges != null && badges.StartsWith(after ? "√" : "×", StringComparison.Ordinal), "badge " + badges);
			return "\"" + key + "\": " + before + " -> " + after + ", badges " + badges;
		});
		yield return Seconds(0.5f);
		Run("toggle.persisted", delegate
		{
			string file = FindPreferenceFile(started);
			Assert(file != null, "no CardsManager preference file was written after the toggle (searched " + Application.persistentDataPath + ")");
			return file;
		});
		if (clicked)
		{
			modal.TestClick(card.ID);
		}
		Check("toggle.restored", UnlockHelpers.GetEnabledState(card) == before);
		List<Unlock> pair = (from u in UnlockHelpers.GetDisplayUnlocksEnumerable()
			where UnlockHelpers.GetEnabledState(u) == before
			select u).Take(2).ToList();
		Run("batch.set", delegate
		{
			Assert(pair.Count == 2, "need two cards");
			int changed = CardPreferenceBatch.Set(pair, autoAdd: false, !before);
			bool ok = pair.All((Unlock u) => UnlockHelpers.GetEnabledState(u) == !before);
			int restored = CardPreferenceBatch.Set(pair, autoAdd: false, before);
			Main.BumpSettingsRevision();
			Assert(changed == 2 && ok, "changed=" + changed);
			Assert(restored == 2 && pair.All((Unlock u) => UnlockHelpers.GetEnabledState(u) == before), "restore failed");
			return "2 cards toggled and restored";
		});
	}

	private static string FindPreferenceFile(DateTime since)
	{
		string root = Application.persistentDataPath;
		if (!Directory.Exists(root))
		{
			return null;
		}
		foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
		{
			if (file.IndexOf("IcedMilo.PlateUp.CardsManager", StringComparison.OrdinalIgnoreCase) >= 0 && File.GetLastWriteTime(file) >= since)
			{
				return file;
			}
		}
		return null;
	}

	private void FavouriteChecks(CardsModal modal)
	{
		Unlock card = UnlockHelpers.GetDisplayUnlocksEnumerable().FirstOrDefault((Unlock u) => !CardCatalog.IsFavourite(u.ID));
		if (card == null)
		{
			Skip("favourite", "every card is already a favourite");
			return;
		}
		int before = modal.CategoryCount(CardsModal.CategoryFavourites);
		Run("favourite.toggle", delegate
		{
			Assert(modal.TestToggleFavourite(card.ID), "cell not found");
			Assert(CardCatalog.IsFavourite(card.ID), "not a favourite");
			Assert(modal.CategoryCount(CardsModal.CategoryFavourites) == before + 1, "count " + modal.CategoryCount(CardsModal.CategoryFavourites));
			string stored = Main.PrefManager.Get<string>("Favourites");
			Assert(CardRules.ParseIds(stored).Contains(card.ID), "preference \"Favourites\" = " + stored);
			modal.TestSelectCategory(CardsModal.CategoryFavourites);
			Assert(modal.VisibleIds().Contains(card.ID), "not listed under Favourites");
			modal.TestSelectCategory(CardsModal.CategoryAll);
			return "Favourites=" + stored;
		});
		modal.TestToggleFavourite(card.ID);
		Check("favourite.restored", !CardCatalog.IsFavourite(card.ID) && modal.CategoryCount(CardsModal.CategoryFavourites) == before);
	}

	private void HoverChecks(CardsModal modal)
	{
		Unlock card = UnlockHelpers.GetDisplayUnlocksEnumerable().FirstOrDefault((Unlock u) => u.Requires != null && u.Requires.Any((Unlock r) => r != null)) ?? UnlockHelpers.GetDisplayUnlocksEnumerable().First();
		Run("hover.tooltip", delegate
		{
			modal.TestSelectCategory(CardsModal.CategoryAll);
			Assert(modal.TestHover(card.ID), "tooltip not shown");
			string text = modal.TooltipText;
			Assert(text.Contains(CMText.Escape(CardRules.StripRichText(UnlockHelpers.GetDisplayName(card)))), "name missing");
			Assert(text.Contains(CMText.Get("autoadd") + ":"), "auto-add status missing");
			if (card.Requires != null && card.Requires.Any((Unlock r) => r != null))
			{
				Assert(text.Contains(CMText.Get("requires") + ":"), "requires missing");
			}
			modal.TestHideTooltip();
			Assert(!modal.TooltipVisible, "tooltip did not hide");
			return "card " + card.ID + ", " + text.Length + " chars";
		});
	}

	private void ModeChecks(CardsModal modal)
	{
		int original = Main.PrefManager.Get<int>("Mode");
		int other = (original + 1) % 3;
		Run("mode.switch", delegate
		{
			modal.TestSetMode(other);
			Assert(Main.PrefManager.Get<int>("Mode") == other, "mode not stored");
			Assert(Main.WhitelistModeEnabled == (other == 2), "whitelist flag");
			return original + " -> " + other;
		});
		modal.TestSetMode(original);
		Check("mode.restored", Main.PrefManager.Get<int>("Mode") == original);
	}

	private void RunChecks(CardsModal modal)
	{
		if (GameInfo.CurrentScene != SceneType.Kitchen)
		{
			Skip("run.category", "not in a restaurant (scene " + GameInfo.CurrentScene + ")");
			return;
		}
		Run("run.category", delegate
		{
			HashSet<int> active = CardCatalog.ReadActiveIds();
			int expected = UnlockHelpers.GetDisplayUnlocksEnumerable().Count((Unlock u) => active.Contains(u.ID));
			Assert(modal.IsCategoryShown(CardsModal.CategoryRun), "In this run hidden");
			Assert(modal.CategoryCount(CardsModal.CategoryRun) == expected, "count " + modal.CategoryCount(CardsModal.CategoryRun) + " != " + expected);
			return expected + " card(s) in this run";
		});
	}

	private IEnumerator PictureChecks(CardsModal modal)
	{
		modal.TestSelectCategory(CardsModal.CategoryAll);
		float end = Time.realtimeSinceStartup + 30f;
		while (Time.realtimeSinceStartup < end && modal.PicturesQueued > 0)
		{
			yield return null;
		}
		Check("pictures.rendered", modal.RenderedPictureCount > 0, modal.RenderedPictureCount + "/" + modal.CellCount + " pictures (" + modal.CardFacePictureCount + " card faces), queue " + modal.PicturesQueued + (string.IsNullOrEmpty(CardPictures.LastError) ? "" : (", last error: " + CardPictures.LastError)));
		SampleTexture("dish_icon_sample.png", (Unlock u) => u is Dish);
		SampleTexture("card_face_sample.png", (Unlock u) => !(u is Dish));
	}

	private void SampleTexture(string fileName, Func<Unlock, bool> filter)
	{
		try
		{
			Unlock unlock = UnlockHelpers.GetDisplayUnlocksEnumerable().FirstOrDefault(filter);
			if (unlock == null || CardPictures.TryGet(unlock, out var texture, out var _) != CardPictures.Result.Ready || texture == null)
			{
				Skip("sample " + fileName, "no picture");
				return;
			}
			File.WriteAllBytes(Path.Combine(OutputDirectory, fileName), texture.EncodeToPNG());
			Log("INFO saved " + fileName + " (" + texture.width + "x" + texture.height + ", card " + unlock.ID + ")");
		}
		catch (Exception ex)
		{
			Skip("sample " + fileName, ex.Message);
		}
	}

	private IEnumerator Screenshots(CardsModal modal)
	{
		Unlock hover = UnlockHelpers.GetDisplayUnlocksEnumerable().FirstOrDefault((Unlock u) => u is Dish);
		yield return Capture(modal, Locale.English, CardsModal.CategoryAll, hover, "modal_en.png");
		Check("lang.en.labels", modal.CategoryLabel(CardsModal.CategoryAll) == "All", modal.CategoryLabel(CardsModal.CategoryAll));
		yield return Capture(modal, Locale.ChineseSimplified, CardsModal.CategoryAll, hover, "modal_zh.png");
		modal = CardsModal.Instance;
		Check("lang.zh.labels", modal.CategoryLabel(CardsModal.CategoryAll) == "全部", modal.CategoryLabel(CardsModal.CategoryAll));
		Check("lang.zh.tooltip", modal.TooltipText.Contains("自动添加"), "");
		Check("lang.zh.cardnames", UnlockHelpers.GetDisplayUnlocksEnumerable().Any((Unlock u) => UnlockHelpers.GetDisplayName(u).Any((char c) => c >= '一' && c <= '鿿')), "card names come from the game's Chinese localisation");
		yield return Capture(modal, Locale.ChineseSimplified, "kind:Main", null, "modal_zh_mains.png");
		Localisation.CurrentLocale = Locale.ChineseTraditional;
		yield return Frames(3);
		modal = CardsModal.Instance;
		Check("lang.zh-tw.labels", modal.CategoryLabel(CardsModal.CategoryAll) == "全部", "Traditional Chinese uses the Chinese UI text");
		Localisation.CurrentLocale = Locale.English;
		yield return Frames(3);
	}

	private IEnumerator Capture(CardsModal modal, Locale locale, string category, Unlock hover, string fileName)
	{
		Localisation.CurrentLocale = locale;
		yield return Frames(3);
		modal = CardsModal.Instance;
		modal.TestSetSearch("");
		modal.TestSelectCategory(category);
		float end = Time.realtimeSinceStartup + 15f;
		while (Time.realtimeSinceStartup < end && modal.PicturesQueued > 0)
		{
			yield return null;
		}
		if (hover != null)
		{
			modal.TestHover(hover.ID);
		}
		bool ok = false;
		string message = "";
		yield return modal.CaptureTo(Path.Combine(OutputDirectory, fileName), delegate(bool success, string result)
		{
			ok = success;
			message = result;
		});
		Check("screenshot " + fileName, ok && File.Exists(Path.Combine(OutputDirectory, fileName)), message);
	}
}
