using System.Collections.Generic;

namespace KitchenCardsManager;

internal sealed class BrowserOptions
{
	private static readonly Dictionary<int, BrowserOptions> ByPlayer;

	internal readonly BrowserPages Pages = new BrowserPages();

	internal int Revision;

	internal string Notice = "";

	internal string ResultText = "";

	internal bool ResultFailure;

	internal bool ResultRequested;

	internal readonly HashSet<int> PendingIds = new HashSet<int>();

	static BrowserOptions()
	{
		ByPlayer = new Dictionary<int, BrowserOptions>();
		CardsManagerController.OperationCompleted += delegate(int id, bool success, string message)
		{
			foreach (BrowserOptions value in ByPlayer.Values)
			{
				if (value.PendingIds.Remove(id))
				{
					value.SetResult(message, !success);
					value.Revision++;
				}
			}
		};
	}

	internal static BrowserOptions ForPlayer(int player)
	{
		if (!ByPlayer.TryGetValue(player, out var value))
		{
			ByPlayer.Add(player, value = new BrowserOptions());
		}
		return value;
	}

	internal void SetResult(string message, bool failure)
	{
		ResultText = message ?? "";
		ResultFailure = failure;
		bool flag = ResultTextPager.NeedsDetails(ResultText);
		ResultRequested = failure && flag;
		string text = ResultTextPager.FirstLine(ResultText);
		if (flag)
		{
			text += CMText.Choose(" · Settings: last operation details", " · 设置中查看上次操作详情");
		}
		Notice = (failure ? "<color=#e87070>" : "<color=#84d6b0>") + CMText.Escape(text) + "</color>";
	}
}
