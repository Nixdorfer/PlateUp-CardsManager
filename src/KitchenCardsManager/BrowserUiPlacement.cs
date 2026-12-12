using UnityEngine;

namespace KitchenCardsManager;

internal static class BrowserUiPlacement
{
	internal static float Depth(Camera camera)
	{
		return camera.nearClipPlane + 1f;
	}

	internal static Rect ScreenBounds(Camera camera, Transform parent, Bounds bounds)
	{
		Vector2 lhs = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
		Vector2 lhs2 = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
		for (int i = 0; i < 4; i++)
		{
			Vector3 position = parent.TransformPoint(new Vector3(((i & 1) == 0) ? bounds.min.x : bounds.max.x, ((i & 2) == 0) ? bounds.min.y : bounds.max.y, bounds.center.z));
			Vector2 rhs = camera.WorldToScreenPoint(position);
			lhs = Vector2.Min(lhs, rhs);
			lhs2 = Vector2.Max(lhs2, rhs);
		}
		return Rect.MinMaxRect(lhs.x, lhs.y, lhs2.x, lhs2.y);
	}

	internal static Rect Place(Camera camera, Transform root, Bounds bounds, Vector2 anchor, Vector2 pivot)
	{
		Rect pixelRect = camera.pixelRect;
		float num = Mathf.Max(4f, pixelRect.height * 0.01f);
		Vector3 vector = new Vector3(pixelRect.center.x, pixelRect.center.y, Depth(camera));
		root.rotation = camera.transform.rotation;
		root.position = camera.ScreenToWorldPoint(vector);
		Rect rect = ScreenBounds(camera, root, bounds);
		float num2 = Mathf.Min(1f, Mathf.Min(Mathf.Max(1f, pixelRect.width - num * 2f) / Mathf.Max(1f, rect.width), Mathf.Max(1f, pixelRect.height - num * 2f) / Mathf.Max(1f, rect.height)));
		if (num2 < 1f)
		{
			root.localScale *= num2;
			rect = ScreenBounds(camera, root, bounds);
		}
		Vector2 vector2 = anchor - new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, pivot.x), Mathf.Lerp(rect.yMin, rect.yMax, pivot.y));
		rect.position += vector2;
		vector2.x += Mathf.Max(0f, pixelRect.xMin + num - rect.xMin) - Mathf.Max(0f, rect.xMax - pixelRect.xMax + num);
		vector2.y += Mathf.Max(0f, pixelRect.yMin + num - rect.yMin) - Mathf.Max(0f, rect.yMax - pixelRect.yMax + num);
		root.position = camera.ScreenToWorldPoint(vector + new Vector3(vector2.x, vector2.y, 0f));
		return ScreenBounds(camera, root, bounds);
	}
}
