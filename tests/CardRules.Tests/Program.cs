using System;
using System.Collections.Generic;
using System.Linq;
using KitchenCardsManager;
using KitchenCardsManager.Net;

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

		ChannelChecks();

		Console.WriteLine(_failed == 0 ? "ALL PASSED" : (_failed + " FAILED"));
		return _failed == 0 ? 0 : 1;
	}

	/// <summary>Request channel: ids, codec, validation, mirror, two-language messages.</summary>
	private static void ChannelChecks()
	{
		// Channel id: high range, positive, distinct from AppliancePicker's and RestaurantFreeBuild's.
		int id = CardsChannelCodec.StableId("PlateUpCardsManager.Channel.v1");
		int[] siblings = CardsChannelCodec.SiblingChannelIds();
		Check(id > 0 && (id & 0x40000000) != 0, "channel id in the high range (" + id + ")");
		Check(!siblings.Contains(id) && siblings[0] != siblings[1], "channel id differs from sibling mods (" + string.Join(",", siblings) + ")");
		Check(CardsChannelCodec.Fnv1a("a") == 0xE40C292Cu, "FNV-1a reference value");
		Check(CardsChannelCodec.StableId("PlateUpCardsManager.Channel.v1") == id, "channel id is stable");

		// Request round trip with characters the format uses.
		CardsRequest request = new CardsRequest
		{
			Op = CardsRequest.OpPref,
			RequestId = "abc:1",
			Sender = "abc",
			Ids = new List<int> { 5, -3, 5 },
			Value = true,
			Key = "CardGroupsEnabled",
			Text = "VANILLA|x=%7C"
		};
		string text = CardsChannelCodec.Encode(request);
		Check(CardsChannelCodec.TryDecodeRequest(text, out CardsRequest back) && back.Op == request.Op && back.RequestId == "abc:1" && back.Sender == "abc" && back.Value && back.Key == request.Key && back.Text == request.Text && back.Ids.SequenceEqual(new[] { -3, 5 }), "request round trip (escaping, ids sorted / unique)");
		Check(CardsChannelCodec.KindOf(text) == "req", "kind of request");
		Check(!CardsChannelCodec.TryDecodeRequest("apcn1|k=req|op=spawn", out _), "AppliancePicker payload is not ours");
		Check(!CardsChannelCodec.TryDecodeRequest(null, out _) && !CardsChannelCodec.TryDecodeRequest("", out _) && !CardsChannelCodec.TryDecodeRequest("garbage", out _), "garbage rejected");
		Check(!CardsChannelCodec.TryDecodeRequest("cmgr1|k=res|op=enable", out _), "a result is not a request");
		Check(CardsChannelCodec.TryDecodeRequest("cmgr1|k=req|op=sync|rid=r|snd=s|future=1", out CardsRequest sync) && sync.Op == "sync" && sync.Ids.Count == 0, "unknown keys ignored, missing keys default");

		// Validation.
		CardsRequest Make(string op, string key = "", string value = "", params int[] ids) => new CardsRequest { Op = op, RequestId = "r:1", Sender = "s", Key = key, Text = value, Ids = ids.ToList() };
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpEnable, ids: new[] { 1, 2 })) == null, "enable ok");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpEnable)) == "net.invalid", "enable without cards");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpAutoAdd, ids: Enumerable.Range(1, CardsChannelCodec.MaxIds + 1).ToArray())) == "net.invalid", "too many cards");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpRunAdd, ids: new[] { 9 })) == null, "run add ok");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpRunRemove, ids: new[] { 9, 10 })) == "net.invalid", "run remove takes one card");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpRunAdd)) == "net.invalid", "run add without card");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpPref, "Mode", "2")) == null, "mode 2 ok");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpPref, "Mode", "3")) == "net.invalid", "mode 3 rejected");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpPref, "CardDayInterval", "-1")) == null && CardsChannelCodec.Validate(Make(CardsRequest.OpPref, "CardDayInterval", "11")) == "net.invalid", "day interval range");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpPref, "CardGroupsEnabled", "MODDED")) == null && CardsChannelCodec.Validate(Make(CardsRequest.OpPref, "CardGroupsEnabled", "modded")) == "net.invalid", "card groups values");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpPref, "AddRemoveValidityCheck", "false")) == null, "rule accepts false");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpPref, "Favourites", "1,2")) == "net.invalid", "favourites stay local");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpPref, "Language", "zh")) == "net.invalid", "unshared preference rejected");
		Check(CardsChannelCodec.Validate(Make("drop.tables")) == "net.invalid", "unknown op rejected");
		Check(CardsChannelCodec.Validate(Make(CardsRequest.OpReset)) == null && CardsChannelCodec.Validate(Make(CardsRequest.OpSync)) == null, "reset / sync ok");
		CardsRequest noSender = Make(CardsRequest.OpSync);
		noSender.Sender = "";
		Check(CardsChannelCodec.Validate(noSender) == "net.invalid", "sender required");
		CardsRequest longId = Make(CardsRequest.OpSync);
		longId.RequestId = new string('x', 65);
		Check(CardsChannelCodec.Validate(longId) == "net.invalid", "request id length limited");

		// Result / done round trips.
		string marked = Bilingual.Mark("Queued adding ", "已加入添加队列：") + "Burgers (5)";
		CardsResult result = new CardsResult { RequestId = "r:1", Sender = "s", Op = "run.add", Ok = true, Message = marked + "|=%", Changed = 3, ErrorKey = "" };
		Check(CardsChannelCodec.TryDecodeResult(CardsChannelCodec.Encode(result), out CardsResult r2) && r2.Ok && r2.Changed == 3 && r2.Message == result.Message && r2.Op == "run.add" && r2.Sender == "s", "result round trip (keeps two-language text)");
		CardsDone done = new CardsDone { Seq = "h:1", Sender = "s", Id = -42, Ok = false, Message = marked };
		Check(CardsChannelCodec.TryDecodeDone(CardsChannelCodec.Encode(done), out CardsDone d2) && d2.Id == -42 && !d2.Ok && d2.Seq == "h:1" && d2.Message == marked, "done round trip");
		Check(CardsChannelCodec.KindOf(CardsChannelCodec.Encode(done)) == "done" && CardsChannelCodec.KindOf("nope") == null, "kind of done / garbage");

		// Two-language messages.
		Check(Bilingual.Resolve(marked, false) == "Queued adding Burgers (5)", "bilingual english");
		Check(Bilingual.Resolve(marked, true) == "已加入添加队列：Burgers (5)", "bilingual chinese");
		Check(Bilingual.Resolve("plain", true) == "plain" && Bilingual.Resolve(null, false) == "", "plain text unchanged");
		Check(Bilingual.Resolve(Bilingual.Mark("A", null) + "-" + Bilingual.Mark("B", "乙"), true) == "A-乙", "missing chinese falls back to english; several pieces");
		Check(Bilingual.Resolve("x\u0001broken", false) == "xbroken", "broken marker does not leak control characters");
		Check(Bilingual.Resolve(Bilingual.Mark("a\u0002b", "c"), false) == "ab", "control characters inside a piece are removed");

		// State round trip and mirror.
		CardsState state = new CardsState { InKitchen = true, RunKnown = true };
		state.Run.UnionWith(new[] { 1, 2 });
		state.Pending.Add(2);
		state.Enabled.UnionWith(Enumerable.Range(1, 900).Select(i => i * 7919));
		state.AutoAdd.Add(7919);
		state.Prefs["Mode"] = "2";
		state.Prefs["CardGroupsEnabled"] = "ALL";
		state.Prefs["AddRemoveValidityCheck"] = "0";
		string stateText = CardsChannelCodec.Encode(state);
		Check(CardsChannelCodec.TryDecodeState(stateText, out CardsState s2) && s2.InKitchen && s2.RunKnown && s2.Run.SetEquals(state.Run) && s2.Pending.SetEquals(state.Pending) && s2.Enabled.SetEquals(state.Enabled) && s2.AutoAdd.SetEquals(state.AutoAdd) && s2.Prefs.Count == 3 && s2.Prefs["Mode"] == "2", "state round trip (" + stateText.Length + " chars for 900 cards)");
		Check(CardsChannelCodec.TryDecodeState("cmgr1|k=state|p.Mode=9|p.Evil=1|p.CardDayInterval=4", out CardsState s3) && !s3.Prefs.ContainsKey("Mode") && !s3.Prefs.ContainsKey("Evil") && s3.Prefs["CardDayInterval"] == "4", "state ignores invalid / unknown settings");
		CardsMirror mirror = new CardsMirror();
		Check(!mirror.Valid && !mirror.TryGet<bool>("7919", out _), "empty mirror answers nothing");
		mirror.Apply(s2);
		Check(mirror.TryGet<bool>("7919", out bool en) && en && mirror.TryGet<bool>("5", out bool en5) && !en5, "mirror enabled state");
		Check(mirror.TryGet<bool>("7919_AutoAdd", out bool aa) && aa && mirror.TryGet<bool>("15838_AutoAdd", out bool aa2) && !aa2, "mirror auto-add state");
		Check(mirror.TryGet<int>("Mode", out int mode) && mode == 2 && mirror.TryGet<bool>("AddRemoveValidityCheck", out bool chk) && !chk && mirror.TryGet<string>("CardGroupsEnabled", out string grp) && grp == "ALL", "mirror shared settings (typed)");
		Check(!mirror.TryGet<string>("Favourites", out _) && !mirror.TryGet<int>("7919", out _) && !mirror.TryGet<bool>("abc", out _), "favourites / non-card keys stay local");
		mirror.ApplyOptimistic(new CardsRequest { Op = CardsRequest.OpEnable, Ids = new List<int> { 5 }, Value = true });
		mirror.ApplyOptimistic(new CardsRequest { Op = CardsRequest.OpPref, Key = "Mode", Text = "0" });
		mirror.ApplyOptimistic(new CardsRequest { Op = CardsRequest.OpPref, Key = "Mode", Text = "8" });
		mirror.ApplyOptimistic(new CardsRequest { Op = CardsRequest.OpRunAdd, Ids = new List<int> { 99 } });
		Check(mirror.TryGet<bool>("5", out bool opt) && opt && mirror.TryGet<int>("Mode", out int m0) && m0 == 0 && mirror.Pending.Contains(99), "optimistic edits shown, invalid value ignored");
		mirror.Revert();
		Check(mirror.TryGet<bool>("5", out bool rev) && !rev && mirror.TryGet<int>("Mode", out int m2) && m2 == 2 && !mirror.Pending.Contains(99), "revert to the host state");
		mirror.Clear();
		Check(!mirror.Valid && !mirror.TryGet<int>("Mode", out _), "cleared mirror answers nothing");
		Check(SharedPrefs.Format(true) == "1" && SharedPrefs.Format(-1) == "-1" && SharedPrefs.Format("ALL") == "ALL", "format typed setting values");

		// Who edits what (host / client roles).
		Check(CardsChannelCodec.ClientRole(false, true, true, 0f) == CardsChannelCodec.RoleLocal && CardsChannelCodec.ClientRole(false, false, false, 99f) == CardsChannelCodec.RoleLocal, "host / single player edit locally");
		Check(CardsChannelCodec.ClientRole(true, false, false, 0f) == CardsChannelCodec.RoleConnecting && CardsChannelCodec.ClientRole(true, true, false, 1f) == CardsChannelCodec.RoleConnecting, "just joined: wait for the host's state (no local writes)");
		Check(CardsChannelCodec.ClientRole(true, false, false, CardsChannelCodec.ConnectGrace) == CardsChannelCodec.RoleLocalOnly, "no channel after the grace period: host lacks this version");
		Check(CardsChannelCodec.ClientRole(true, true, false, CardsChannelCodec.ConnectGrace + 1f) == CardsChannelCodec.RoleShared, "channel up after the grace period: send to the host");
		Check(CardsChannelCodec.ClientRole(true, false, true, 0f) == CardsChannelCodec.RoleShared && CardsChannelCodec.ClientRole(true, true, true, 0f) == CardsChannelCodec.RoleShared, "host state known: send to the host (also while the channel is reconnecting)");
		Check(!CardsChannelCodec.ExpectsReply(CardsRequest.OpSync) && new[] { CardsRequest.OpEnable, CardsRequest.OpAutoAdd, CardsRequest.OpPref, CardsRequest.OpReset, CardsRequest.OpRunAdd, CardsRequest.OpRunRemove }.All(CardsChannelCodec.ExpectsReply), "only sync has no reply to wait for");
	}
}
