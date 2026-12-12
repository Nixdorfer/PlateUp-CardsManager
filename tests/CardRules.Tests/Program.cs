using System;
using System.Collections.Generic;
using KitchenCardsManager;

internal static class Program
{
	private static int _failed;

	private static void Check(bool condition, string name)
	{
		Console.WriteLine((condition ? "PASS " : "FAIL ") + name);
		if (!condition)
		{
			_failed++;
		}
	}

	private static bool Near(float a, float b)
	{
		return Math.Abs(a - b) < 0.5f;
	}

	private static int Main()
	{
		Check(CardRules.Classify(CardRules.DishBase, 0, false, false) == CardKind.Main, "base dish is a main");
		Check(CardRules.Classify(CardRules.DishMain, 0, false, false) == CardKind.Main, "main dish");
		Check(CardRules.Classify(CardRules.DishSide, 0, false, false) == CardKind.Side, "side");
		Check(CardRules.Classify(CardRules.DishStarter, 0, false, false) == CardKind.Starter, "starter");
		Check(CardRules.Classify(CardRules.DishDessert, 0, false, false) == CardKind.Dessert, "dessert");
		Check(CardRules.Classify(CardRules.DishExtra, 0, false, false) == CardKind.Extra, "extra");
		Check(CardRules.Classify(6, 0, false, false) == CardKind.OtherDish, "null dish type");
		Check(CardRules.Classify(CardRules.DishMain, CardRules.CardHeat, false, false) == CardKind.Main, "dish wins over card type");
		Check(CardRules.Classify(-1, CardRules.CardFranchiseTier, false, false) == CardKind.Franchise, "franchise");
		Check(CardRules.Classify(-1, CardRules.CardThemeUnlock, false, false) == CardKind.Themes, "theme by card type");
		Check(CardRules.Classify(-1, CardRules.CardDefault, true, false) == CardKind.Themes, "theme by class");
		Check(CardRules.Classify(-1, CardRules.CardHeat, false, false) == CardKind.HeatChill, "heat");
		Check(CardRules.Classify(-1, CardRules.CardChill, false, false) == CardKind.HeatChill, "chill");
		Check(CardRules.Classify(-1, CardRules.CardHalloweenTreat, false, false) == CardKind.Halloween, "treat");
		Check(CardRules.Classify(-1, CardRules.CardHalloweenTrick, false, false) == CardKind.Halloween, "trick");
		Check(CardRules.Classify(-1, CardRules.CardSetting, false, false) == CardKind.Settings, "setting");
		Check(CardRules.Classify(-1, CardRules.CardDefault, false, true) == CardKind.Customers, "customers");
		Check(CardRules.Classify(-1, CardRules.CardDefault, false, false) == CardKind.Effects, "effects");
		Check(CardRules.Classify(-1, CardRules.CardContract, false, false) == CardKind.Other, "contract -> other");

		string[] fields = { "Burgers", "汉堡", "Serve burgers with cheese", null };
		Check(CardRules.MatchesSearch(null, fields, 5), "null query matches");
		Check(CardRules.MatchesSearch("   ", fields, 5), "blank query matches");
		Check(CardRules.MatchesSearch("burg", fields, 5), "substring");
		Check(CardRules.MatchesSearch("CHEESE burgers", fields, 5), "words in any order, case-insensitive");
		Check(CardRules.MatchesSearch("汉堡", fields, 5), "chinese");
		Check(CardRules.MatchesSearch("汉堡　cheese", fields, 5), "ideographic space separates words");
		Check(!CardRules.MatchesSearch("pizza", fields, 5), "no match");
		Check(!CardRules.MatchesSearch("burg pizza", fields, 5), "every word must match");
		Check(CardRules.MatchesSearch("-123456", fields, -123456), "negative id");
		Check(!CardRules.MatchesSearch("12345", fields, 123456), "partial id does not match");
		Check(!CardRules.MatchesSearch("x", null, 1), "null fields");

		HashSet<int> ids = CardRules.ParseIds(" 3, -7,abc,,3;12,0 ");
		Check(ids.SetEquals(new[] { 3, -7, 12 }), "parse ids");
		Check(CardRules.ParseIds(null).Count == 0 && CardRules.ParseIds("").Count == 0, "parse empty");
		Check(CardRules.FormatIds(new[] { 12, 3, -7, 3, 0 }) == "-7,3,12", "format ids sorted, unique, no zero");
		Check(CardRules.FormatIds(null) == "", "format null");
		Check(CardRules.ParseIds(CardRules.FormatIds(ids)).SetEquals(ids), "round trip");

		Check(CardRules.StripRichText("<sprite name=\"coin\"> Gain <b>5</b><br>more <style=desc>x</style>") == "Gain 5\nmore x", "strip tags");
		Check(CardRules.StripRichText("a < b") == "a < b", "lone < kept");
		Check(CardRules.StripRichText(null) == "", "strip null");
		Check(CardRules.Tokenize(" a  b ").Length == 2, "tokenize");

		// Window fit: 1200 x 680 window on a 1280 x 720 reference canvas, match 0.5, 8 units margin.
		CardRules.CanvasSize(1920f, 1080f, 1280f, 720f, 0.5f, out float w169, out float h169);
		Check(Near(w169, 1280f) && Near(h169, 720f), "16:9 canvas is the reference size");
		Check(Near(CardRules.FitScale(w169, h169, 1200f, 680f, 8f), 1f), "16:9 needs no scaling");
		CardRules.CanvasSize(2560f, 1080f, 1280f, 720f, 0.5f, out float wUw, out float hUw);
		Check(hUw < 680f && CardRules.FitScale(wUw, hUw, 1200f, 680f, 8f) * 680f <= hUw - 16f + 0.01f, "21:9 2560x1080 fits vertically (canvas h " + hUw.ToString("0") + ")");
		CardRules.CanvasSize(3440f, 1440f, 1280f, 720f, 0.5f, out float wUw2, out float hUw2);
		Check(CardRules.FitScale(wUw2, hUw2, 1200f, 680f, 8f) * 680f <= hUw2 - 16f + 0.01f, "21:9 3440x1440 fits vertically (canvas h " + hUw2.ToString("0") + ")");
		CardRules.CanvasSize(1024f, 768f, 1280f, 720f, 0.5f, out float w43, out float h43);
		float s43 = CardRules.FitScale(w43, h43, 1200f, 680f, 8f);
		Check(w43 < 1200f && s43 * 1200f <= w43 - 16f + 0.01f, "4:3 1024x768 fits horizontally (canvas w " + w43.ToString("0") + ")");
		Check(Near(CardRules.FitScale(4000f, 4000f, 1200f, 680f, 8f), 1f), "never scaled up");
		Check(Near(CardRules.FitScale(0f, 0f, 1200f, 680f, 8f), 1f), "unknown canvas size keeps scale 1");

		Console.WriteLine(_failed == 0 ? "ALL PASSED" : (_failed + " FAILED"));
		return _failed == 0 ? 0 : 1;
	}
}
