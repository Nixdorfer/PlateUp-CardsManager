using System;

namespace KitchenCardsManager.Helpers;

internal sealed class HoldGesture
{
	private bool _down;

	internal float Elapsed { get; private set; }

	internal bool Fired { get; private set; }

	internal HoldResult Tick(bool down, bool released, float delta, float threshold)
	{
		if (down)
		{
			_down = true;
			if (!Fired)
			{
				Elapsed += Math.Max(0f, Math.Min(delta, 0.1f));
				if (Elapsed >= Math.Max(0.1f, threshold))
				{
					Fired = true;
					return HoldResult.Hold;
				}
			}
			return HoldResult.None;
		}
		bool num = released && _down && !Fired;
		Cancel();
		if (!num)
		{
			return HoldResult.None;
		}
		return HoldResult.Tap;
	}

	internal void Cancel()
	{
		Elapsed = 0f;
		Fired = false;
		_down = false;
	}
}
