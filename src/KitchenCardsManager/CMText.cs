using System;
using System.Collections.Generic;
using System.Globalization;
using KitchenData;
using TMPro;
using UnityEngine;

namespace KitchenCardsManager;

internal static class CMText
{
	private readonly struct Translation
	{
		internal readonly string English;

		internal readonly string Chinese;

		internal Translation(string english, string chinese)
		{
			English = english;
			Chinese = chinese;
		}
	}

	private static readonly Dictionary<string, Translation> Text = new Dictionary<string, Translation>(StringComparer.Ordinal)
	{
		["settings"] = new Translation("Settings", "设置"),
		["language"] = new Translation("Language", "界面语言"),
		["language.auto"] = new Translation("Follow game", "跟随游戏"),
		["back"] = new Translation("Back", "返回"),
		["cancel"] = new Translation("Cancel", "取消"),
		["confirm"] = new Translation("Confirm", "确认"),
		["default"] = new Translation("Default", "默认"),
		["mode"] = new Translation("Mode", "模式"),
		["mode.vanilla"] = new Translation("Vanilla", "原版"),
		["mode.blacklist"] = new Translation("Blacklist", "黑名单"),
		["mode.whitelist"] = new Translation("Whitelist", "白名单"),
		["mode.vanilla.help"] = new Translation("The game chooses cards normally. Saved card preferences are kept.", "按照游戏原本规则选卡；已保存的卡片设置会保留。"),
		["mode.blacklist.help"] = new Translation("Disabled cards are excluded from card choices.", "抽卡时排除已禁用的卡片。"),
		["mode.whitelist.help"] = new Translation("Only enabled cards are allowed in card choices.", "抽卡时只使用已启用的卡片。"),
		["cards.open"] = new Translation("Open Cards Menu", "打开卡片菜单"),
		["rules"] = new Translation("Card Rules", "卡片规则"),
		["reset.mode"] = new Translation("Reset mode to Vanilla", "自动恢复原版模式"),
		["reset.never"] = new Translation("Never", "从不"),
		["reset.newrun"] = new Translation("When starting a new run", "开始新餐厅时"),
		["reset.hq"] = new Translation("When entering HQ", "进入大厅时"),
		["groups"] = new Translation("Enabled card groups", "卡片来源"),
		["groups.all"] = new Translation("All cards", "全部卡片"),
		["groups.vanilla"] = new Translation("Vanilla cards only", "仅原版卡片"),
		["groups.modded"] = new Translation("Modded cards only", "仅模组卡片"),
		["day.interval"] = new Translation("Card day interval", "抽卡天数间隔"),
		["day.none"] = new Translation("No card days", "不进行抽卡"),
		["combination"] = new Translation("Impossible card combinations", "不兼容的卡片组合"),
		["combination.prevent"] = new Translation("Prevent", "阻止"),
		["combination.allow"] = new Translation("Allow", "允许"),
		["combination.help"] = new Translation("Allowing incompatible combinations can break a run. ID, duplicate and removal safety checks still apply.", "允许不兼容的组合可能影响餐厅运行；有效 ID、重复请求和删除保护仍会检查。"),
		["controls"] = new Translation("Controls Behavior", "操作设置"),
		["hold.enable"] = new Translation("Enable / disable hold time", "整行启用／禁用长按时长"),
		["hold.addremove"] = new Translation("Add / remove hold time", "添加／移除长按时长"),
		["hold.autoadd"] = new Translation("Auto-add hold time", "整行自动添加长按时长"),
		["seconds"] = new Translation("{0} seconds", "{0} 秒"),
		["second"] = new Translation("1 second", "1 秒"),
		["display"] = new Translation("Display", "显示设置"),
		["dish.grouping"] = new Translation("Dish card grouping", "菜品卡片分组"),
		["dish.bytype"] = new Translation("By type", "按菜品类型"),
		["cards.reset"] = new Translation("Reset Card Settings", "重置卡片设置"),
		["cards.reset.title"] = new Translation("Reset card settings?", "重置卡片设置？"),
		["cards.reset.help"] = new Translation("Restore card availability, auto-add selections and card rules to defaults. Cards in the current restaurant, language and controls are unchanged.", "恢复卡片启用状态、自动添加选项和卡片规则的默认值。当前餐厅的卡片、界面语言及操作设置保持不变。"),
		["cards.reset.accept"] = new Translation("Reset to defaults", "恢复默认设置"),
		["cards.reset.complete"] = new Translation("Card settings restored to defaults.", "卡片设置已恢复默认值。"),
		["empty"] = new Translation("No cards on this page", "此分组暂无卡片"),
		["enabled"] = new Translation("Enabled", "已启用"),
		["disabled"] = new Translation("Disabled", "已禁用"),
		["autoadd"] = new Translation("Auto-add", "自动添加"),
		["current"] = new Translation("In this restaurant", "当前卡片"),
		["requires"] = new Translation("Requires", "前置卡片"),
		["blockedby"] = new Translation("Blocked by", "冲突卡片"),
		["all"] = new Translation("All", "全部"),
		["on"] = new Translation("On", "开启"),
		["off"] = new Translation("Off", "关闭"),
		["heat"] = new Translation("Heat", "热力卡"),
		["chill"] = new Translation("Chill", "清凉卡"),
		["host.only"] = new Translation("Only the host can change cards in the current restaurant.", "只有主机可以修改当前餐厅的卡片。"),
		["pending"] = new Translation("Request queued", "请求已受理"),
		["complete"] = new Translation("Completed", "操作完成")
	};

	private static readonly HashSet<string> MissingKeys = new HashSet<string>(StringComparer.Ordinal);

	private static string LastPreference;

	private static Locale LastLocale;

	private static bool Chinese;

	private static int LanguageRevision;

	private static bool FontWarningLogged;

	internal static bool IsChinese
	{
		get
		{
			RefreshLanguage();
			return Chinese;
		}
	}

	internal static int Revision
	{
		get
		{
			RefreshLanguage();
			return LanguageRevision;
		}
	}

	internal static bool ResolveChinese(string preference, Locale gameLocale)
	{
		if (string.Equals(preference, "zh-CN", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (string.Equals(preference, "en", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return gameLocale == Locale.ChineseSimplified;
	}

	internal static bool RefreshLanguage()
	{
		string text = "auto";
		if (Main.PrefManager != null && Main.PrefManager.TryGet<string>("Language", out var value))
		{
			text = value ?? "auto";
		}
		Locale currentLocale = Localisation.CurrentLocale;
		if (LastPreference == text && LastLocale == currentLocale)
		{
			return false;
		}
		LastPreference = text;
		LastLocale = currentLocale;
		Chinese = ResolveChinese(text, currentLocale);
		LanguageRevision++;
		return true;
	}

	internal static string Escape(string value)
	{
		return (value ?? string.Empty).Replace("<", "＜").Replace(">", "＞");
	}

	internal static string Choose(string english, string chinese)
	{
		string text;
		if (!IsChinese || string.IsNullOrEmpty(chinese))
		{
			text = english;
			if (text == null)
			{
				return string.Empty;
			}
		}
		else
		{
			text = chinese;
		}
		return text;
	}

	internal static string Get(string key, params object[] args)
	{
		if (key == null)
		{
			return string.Empty;
		}
		string text;
		if (Text.TryGetValue(key, out var value))
		{
			text = Choose(value.English, value.Chinese);
		}
		else
		{
			text = key;
			if (MissingKeys.Add(key))
			{
				Main.LogWarning("Missing UI translation: " + key);
			}
		}
		if (args == null || args.Length == 0)
		{
			return text;
		}
		try
		{
			return string.Format(IsChinese ? CultureInfo.GetCultureInfo("zh-CN") : CultureInfo.InvariantCulture, text, args);
		}
		catch (FormatException)
		{
			Main.LogWarning("Invalid UI translation format: " + key);
			return text;
		}
	}

	internal static void ApplyFonts(Transform root)
	{
		if (root == null)
		{
			return;
		}
		bool isChinese = IsChinese;
		if (isChinese && GameData.Main?.Fonts == null)
		{
			return;
		}
		TMP_Text[] componentsInChildren = root.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text tMP_Text in componentsInChildren)
		{
			LocalizedTextStyle localizedTextStyle = tMP_Text.GetComponent<LocalizedTextStyle>();
			if (localizedTextStyle == null)
			{
				if (!isChinese)
				{
					continue;
				}
				localizedTextStyle = tMP_Text.gameObject.AddComponent<LocalizedTextStyle>();
			}
			localizedTextStyle.Initialise(tMP_Text);
			TMP_FontAsset font = (isChinese ? FindFont(localizedTextStyle.OriginalFont, Locale.ChineseSimplified) : localizedTextStyle.OriginalFont);
			localizedTextStyle.Apply(font, isChinese);
		}
	}

	private static TMP_FontAsset FindFont(TMP_FontAsset currentFont, Locale locale)
	{
		TMP_FontAsset tMP_FontAsset = null;
		foreach (FontLookup font in GameData.Main.Fonts)
		{
			if (!((UnityEngine.Object)(object)font == null) && font.Substitutions != null && ((font.Substitutions.TryGetValue(locale, out var value) && !(value == null)) || (locale != Locale.ChineseSimplified && font.Substitutions.TryGetValue(Locale.Default, out value) && !(value == null))))
			{
				if (tMP_FontAsset == null)
				{
					tMP_FontAsset = value;
				}
				if ((font.BaseFonts != null && font.BaseFonts.Contains(currentFont)) || font.Substitutions.ContainsValue(currentFont))
				{
					return value;
				}
			}
		}
		if (tMP_FontAsset == null && locale == Locale.ChineseSimplified && !FontWarningLogged)
		{
			FontWarningLogged = true;
			Main.LogWarning("The game's Chinese font is unavailable; Chinese UI glyphs may be missing.");
		}
		return tMP_FontAsset;
	}
}
