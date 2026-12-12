using Kitchen.Modules;
using UnityEngine;

namespace KitchenCardsManager;

internal sealed class CardsManagerResetMenu : CardsManagerLocalizedMenu
{
	private bool Completed;

	internal CardsManagerResetMenu(Transform container, ModuleList moduleList)
		: base(container, moduleList)
	{
	}

	public override void Setup(int player_id)
	{
		Completed = false;
		base.Setup(player_id);
	}

	protected override void BuildMenu()
	{
		AddLabel(CMText.Get(Completed ? "cards.reset" : "cards.reset.title"));
		if (Completed)
		{
			AddInfo(CMText.Get("cards.reset.complete"));
			Back();
			return;
		}
		AddInfo(CMText.Get("cards.reset.help"));
		AddButton(CMText.Get("cancel"), delegate
		{
			RequestPreviousMenu();
		});
		AddButton(CMText.Get("cards.reset.accept"), delegate
		{
			if (Net.CardsNet.ClientMode)
			{
				// On a client the host's settings are reset (request channel).
				bool sent = Net.CardsNet.Send(new Net.CardsRequest
				{
					Op = Net.CardsRequest.OpReset
				}, delegate(Net.CardsResult result)
				{
					if (!result.Ok)
					{
						OperationLog.SetResult(Net.CardsNet.Describe(result), failure: true);
					}
				});
				if (!sent)
				{
					OperationLog.SetResult(CMText.Get("net.unavailable"), failure: true);
					return;
				}
			}
			else
			{
				Main.ResetCardSettings();
			}
			Completed = true;
			QueueRedraw();
		});
	}
}
