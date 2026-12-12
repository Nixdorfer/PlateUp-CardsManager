using Kitchen;

namespace KitchenCardsManager.Helpers;

internal class NetworkHelper
{
	internal static bool IsHost()
	{
		return Session.HostIdentifier == 0;
	}
}
