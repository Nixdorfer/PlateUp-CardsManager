using Kitchen;
using KitchenCardsManager.Helpers;
using KitchenData;
using TMPro;
using UnityEngine;

namespace KitchenCardsManager;

public sealed class UnlockCardState
{
	private const string IconName = "Cards Manager Auto Add";

	private readonly TextMeshPro AutoAddIcon;

	private AutoAddIndicatorState? LastState;

	private Bounds AutoAddBounds;

	private bool HasAutoAddBounds;

	public UnlockCardState(UnlockCardElement attachTo)
	{
		if (attachTo == null)
		{
			return;
		}
		Transform transform = attachTo.transform.Find("Body");
		TextMeshPro textMeshPro = transform?.Find("Icon")?.GetComponent<TextMeshPro>();
		if (!(textMeshPro == null))
		{
			Transform transform2 = transform.Find("Cards Manager Auto Add") ?? transform.Find("Auto Add Icon");
			GameObject gameObject = ((transform2 != null) ? transform2.gameObject : Object.Instantiate(textMeshPro.gameObject, transform, worldPositionStays: false));
			gameObject.name = "Cards Manager Auto Add";
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			AutoAddIcon = gameObject.GetComponent<TextMeshPro>();
			if (AutoAddIcon != null)
			{
				RectTransform rectTransform = AutoAddIcon.rectTransform;
				rectTransform.anchorMin = (rectTransform.anchorMax = (rectTransform.pivot = new Vector2(0.5f, 0.5f)));
				rectTransform.sizeDelta = textMeshPro.rectTransform.rect.size;
				AutoAddIcon.margin = Vector4.zero;
				AutoAddIcon.alignment = TextAlignmentOptions.Center;
				AutoAddIcon.enableAutoSizing = false;
				AutoAddIcon.fontSize = textMeshPro.fontSize;
				AutoAddIcon.richText = true;
				AutoAddIcon.enableWordWrapping = false;
				AutoAddIcon.overflowMode = TextOverflowModes.Overflow;
				AutoAddIcon.color = Color.white;
				AutoAddIcon.text = "<sprite name=\"upgrade\" tint=1>";
				AutoAddIcon.havePropertiesChanged = true;
			}
			gameObject.transform.localScale = textMeshPro.transform.localScale * 0.8f;
			gameObject.transform.localRotation = textMeshPro.transform.localRotation;
			gameObject.transform.localPosition = new Vector3(-1.15f, 0.5f, -0.13f);
			gameObject.SetActive(value: false);
		}
	}

	internal bool TryGetAutoAddScreenBounds(Camera camera, out Rect bounds)
	{
		bounds = default(Rect);
		if (AutoAddIcon == null || camera == null)
		{
			return false;
		}
		if (!HasAutoAddBounds)
		{
			bool activeSelf = AutoAddIcon.gameObject.activeSelf;
			try
			{
				if (!activeSelf)
				{
					AutoAddIcon.gameObject.SetActive(value: true);
				}
				AutoAddIcon.ForceMeshUpdate(ignoreActiveState: true);
				if (AutoAddIcon.textInfo == null || AutoAddIcon.textInfo.spriteCount == 0)
				{
					return false;
				}
				AutoAddBounds = AutoAddIcon.textBounds;
				HasAutoAddBounds = AutoAddBounds.size.x > 0f && AutoAddBounds.size.y > 0f;
			}
			finally
			{
				if (!activeSelf && AutoAddIcon != null)
				{
					AutoAddIcon.gameObject.SetActive(value: false);
				}
			}
		}
		if (!HasAutoAddBounds)
		{
			return false;
		}
		bounds = BrowserUiPlacement.ScreenBounds(camera, AutoAddIcon.transform, AutoAddBounds);
		if (bounds.width > 0f)
		{
			return bounds.height > 0f;
		}
		return false;
	}

	public void UpdateAutoAdd(Unlock unlock)
	{
		if (AutoAddIcon == null)
		{
			return;
		}
		AutoAddIndicatorState state = AutoAddPresentation.GetState(unlock);
		if (LastState != state)
		{
			if (state != AutoAddIndicatorState.Hidden)
			{
				AutoAddIcon.text = "<color=" + state switch
				{
					AutoAddIndicatorState.MissingRequirement => "#ffff00", 
					AutoAddIndicatorState.Ready => "#00ff00", 
					_ => "#ff0000", 
				} + "><sprite name=\"upgrade\" tint=1></color>";
			}
			AutoAddIcon.gameObject.SetActive(state != AutoAddIndicatorState.Hidden);
			LastState = state;
		}
	}
}
