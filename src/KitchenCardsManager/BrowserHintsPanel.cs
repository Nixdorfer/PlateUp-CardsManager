using System;
using System.Collections.Generic;
using Controllers;
using Kitchen;
using Kitchen.Modules;
using KitchenData;
using Platforms;
using TMPro;
using UnityEngine;

namespace KitchenCardsManager;

internal sealed class BrowserHintsPanel : IDisposable
{
	private sealed class Row
	{
		internal LabelElement Label;

		internal TMP_Text[] Text;
	}

	private const float Width = 3.4f;

	private const float BodyPixels = 21f;

	private const float HeadingPixels = 24f;

	private const float WidthInTextLines = 14f;

	private const float MeasurementFontSize = 100f;

	private static readonly string[] Actions = new string[9]
	{
		Controls.MenuUp,
		Controls.MenuDown,
		Controls.MenuLeft,
		Controls.MenuRight,
		Controls.Interact2,
		Controls.Interact1,
		Controls.StopMoving,
		Controls.Interact3,
		Controls.MenuCancel
	};

	private readonly int Player;

	private readonly GameObject Root;

	private readonly PanelElement Panel;

	private readonly ModuleList Modules = new ModuleList
	{
		Padding = 0.06f
	};

	private readonly List<Row> Rows = new List<Row>();

	private readonly string[] Icons = new string[Actions.Length];

	private IInputSource InputSource;

	private ControllerIcons IconProvider;

	private int Controller = int.MinValue;

	private int LanguageRevision = -1;

	private bool BindingsDirty = true;

	private bool LayoutDirty = true;

	private bool CurrentCardsPage;

	private bool Visible = true;

	private bool Disposed;

	private bool InputWarningLogged;

	private Camera UICamera;

	private Vector3 AnchorPosition;

	private Vector3 AnchorScale;

	private Vector2 AnchorPixels;

	private Rect Viewport;

	private float PixelScale = 1f;

	private float LineHeight = 0.2f;

	private float LayoutWidth = 3.4f;

	private float MaximumHeight = float.PositiveInfinity;

	internal BrowserHintsPanel(Transform menuContainer, int player)
	{
		if (menuContainer == null)
		{
			throw new ArgumentNullException("menuContainer");
		}
		Player = player;
		Root = new GameObject("Cards Manager Controls");
		try
		{
			Attach(menuContainer);
			AnchorPosition = Root.transform.localPosition;
			AnchorScale = Root.transform.localScale;
			Panel = ModuleDirectory.Add<PanelElement>(Root.transform);
			Panel.SetTarget(null);
			Refresh(currentCardsPage: false);
		}
		catch
		{
			Dispose();
			throw;
		}
	}

	private void Attach(Transform menuContainer)
	{
		Transform transform = menuContainer;
		ControlRebindElement controlRebindElement = null;
		PlayerPauseView componentInParent = menuContainer.GetComponentInParent<PlayerPauseView>();
		if (componentInParent != null && componentInParent.Container != null)
		{
			transform = componentInParent.Container.transform;
			UICamera = componentInParent.UICamera;
			ControlRebindElement[] componentsInChildren = transform.GetComponentsInChildren<ControlRebindElement>(includeInactive: true);
			foreach (ControlRebindElement controlRebindElement2 in componentsInChildren)
			{
				if (controlRebindElement2.transform.parent == transform)
				{
					controlRebindElement = controlRebindElement2;
					break;
				}
			}
		}
		else
		{
			MainMenuView componentInParent2 = menuContainer.GetComponentInParent<MainMenuView>();
			if (componentInParent2 != null && componentInParent2.Container != null)
			{
				transform = componentInParent2.Container.transform;
			}
		}
		Root.transform.SetParent(transform, worldPositionStays: false);
		Root.transform.localPosition = new Vector3(-5f, -0.8f, 0f);
		if (controlRebindElement == null)
		{
			return;
		}
		Vector3 position = Vector3.zero;
		PanelElement[] componentsInChildren2 = controlRebindElement.GetComponentsInChildren<PanelElement>(includeInactive: true);
		foreach (PanelElement panelElement in componentsInChildren2)
		{
			if (panelElement.Target != null)
			{
				position = panelElement.Target.BoundingBox.center;
				break;
			}
		}
		Root.transform.position = controlRebindElement.transform.TransformPoint(position);
		Root.transform.localRotation = controlRebindElement.transform.localRotation;
		Root.transform.localScale = controlRebindElement.transform.localScale;
	}

	internal void Refresh(bool currentCardsPage)
	{
		if (Disposed)
		{
			return;
		}
		if (Root == null)
		{
			Dispose();
			return;
		}
		if (CurrentCardsPage != currentCardsPage)
		{
			CurrentCardsPage = currentCardsPage;
			LayoutDirty = true;
		}
		if (!Visible || !Root.activeInHierarchy)
		{
			Unsubscribe();
			BindingsDirty = true;
			return;
		}
		RefreshDisplayMetrics();
		IInputSource defaultInputSource = InputSourceIdentifier.DefaultInputSource;
		if (InputSource != defaultInputSource)
		{
			Unsubscribe();
			InputSource = defaultInputSource;
			if (InputSource != null)
			{
				InputSource.OnBindingChange += BindingChanged;
			}
			Controller = int.MinValue;
			BindingsDirty = true;
			InputWarningLogged = false;
		}
		int revision = CMText.Revision;
		if (LanguageRevision != revision)
		{
			LanguageRevision = revision;
			LayoutDirty = (BindingsDirty = true);
		}
		ControllerIcons controllerIcons = GameData.Main?.GlobalLocalisation?.ControllerIcons;
		if (IconProvider != controllerIcons)
		{
			IconProvider = controllerIcons;
			BindingsDirty = true;
		}
		try
		{
			int num = (int)((InputSource == null) ? ((ControllerType)(-1)) : InputSource.GetCurrentController(Player));
			if (Controller != num)
			{
				Controller = num;
				BindingsDirty = true;
			}
			if (BindingsDirty)
			{
				RefreshBindings();
			}
		}
		catch (Exception ex)
		{
			if (!InputWarningLogged)
			{
				InputWarningLogged = true;
				Main.LogWarning("Could not read card browser button prompts: " + ex.Message);
			}
			for (int i = 0; i < Icons.Length; i++)
			{
				SetIcon(i, CMText.Choose("[unbound]", "[未绑定]"));
			}
			BindingsDirty = true;
		}
		if (LayoutDirty && Visible && Root.activeInHierarchy)
		{
			Draw();
		}
	}

	private void RefreshBindings()
	{
		for (int i = 0; i < Actions.Length; i++)
		{
			string text = InputSource?.GetBindingName(Player, Actions[i]);
			string icon = ((string.IsNullOrEmpty(text) || text == "?") ? CMText.Choose("[unbound]", "[未绑定]") : ("[" + Escape(text) + "]"));
			if (InputSource != null && (UnityEngine.Object)(object)IconProvider != null && !string.IsNullOrEmpty(text) && text != "?")
			{
				icon = IconProvider.GetTMPIcon(InputSource.GetCurrentController(Player), text);
			}
			SetIcon(i, icon);
		}
		BindingsDirty = false;
	}

	private void SetIcon(int index, string icon)
	{
		if (!(Icons[index] == icon))
		{
			Icons[index] = icon;
			LayoutDirty = true;
		}
	}

	private void BindingChanged(int player, string action)
	{
		if (!Disposed && Visible && player == Player && (string.IsNullOrEmpty(action) || Array.IndexOf(Actions, action) >= 0))
		{
			BindingsDirty = true;
		}
	}

	private void Draw()
	{
		Root.transform.localPosition = AnchorPosition;
		Root.transform.localScale = AnchorScale;
		float num = 1f;
		DrawRows(num);
		for (int i = 0; i < 4; i++)
		{
			if (!(Panel.BoundingBox.size.y > MaximumHeight))
			{
				break;
			}
			float y = Panel.BoundingBox.size.y;
			num *= Mathf.Min(0.95f, MaximumHeight / y * 0.98f);
			DrawRows(num);
		}
		KeepInViewport();
		LayoutDirty = false;
	}

	private void DrawRows(float fit)
	{
		int num = 0;
		SetRow(num++, CMText.Choose("Controls and status", "操作与状态"), fit, heading: true);
		SetRow(num++, Icons[0] + Icons[1] + Icons[2] + Icons[3] + " " + CMText.Choose("Select row / card", "选择行／卡片"), fit);
		SetRow(num++, Icons[4] + " " + CMText.Choose("Next page", "切换页面"), fit);
		SetRow(num++, Icons[5] + " " + CMText.Choose("Enable / disable\nTap: card; hold: row", "启用／禁用\n短按：单张；长按：整行"), fit);
		SetRow(num++, Icons[6] + " " + CMText.Choose("Auto-add\nTap: card; hold: row", "自动添加\n短按：单张；长按：整行"), fit);
		SetRow(num++, Icons[7] + " " + (CurrentCardsPage ? CMText.Choose("Hold: remove card", "长按：移除卡片") : CMText.Choose("Hold: add card", "长按：添加卡片")), fit);
		SetRow(num++, Icons[8] + " " + CMText.Get("back"), fit);
		SetRow(num++, CMText.Choose("Auto-add status", "自动添加标记"), fit, heading: true);
		SetRow(num++, "<color=#00ff00><b>+</b></color> " + CMText.Choose("Ready", "已就绪"), fit);
		SetRow(num++, "<color=#ffff00><b>+</b></color> " + CMText.Choose("Missing prerequisites", "缺少前置卡片"), fit);
		SetRow(num++, "<color=#ff0000><b>+</b></color> " + CMText.Choose("Unavailable / conflict", "无法添加／冲突"), fit);
		ArrangeRows(LineHeight * 0.3f * fit);
		Panel.SetTarget(Modules);
	}

	private void ArrangeRows(float gap)
	{
		float num = 0f;
		for (int i = 0; i < Rows.Count; i++)
		{
			LabelElement label = Rows[i].Label;
			float y = label.BoundingBox.size.y;
			Vector2 position = (label.Position = new Vector2(0f, num - y * 0.5f));
			Modules.Modules[i].Position = position;
			num -= y + gap;
		}
		Vector2 vector2 = Modules.BoundingBox.center;
		for (int j = 0; j < Rows.Count; j++)
		{
			Rows[j].Label.Position -= vector2;
			Modules.Modules[j].Position = Rows[j].Label.Position;
		}
	}

	private void SetRow(int index, string content, float fit, bool heading = false)
	{
		if (index == Rows.Count)
		{
			LabelElement labelElement = ModuleDirectory.Add<LabelElement>(Root.transform);
			TMP_Text[] componentsInChildren = labelElement.GetComponentsInChildren<TMP_Text>(includeInactive: true);
			Rows.Add(new Row
			{
				Label = labelElement,
				Text = componentsInChildren
			});
			Modules.AddModule(labelElement, Vector2.zero);
		}
		Row row = Rows[index];
		row.Label.SetStyle(ElementStyle.Default);
		row.Label.SetLabel(content);
		CMText.ApplyFonts(row.Label.transform);
		float num = LineHeight * fit * (heading ? 1.1428572f : 1f);
		float num2 = 0f;
		for (int i = 0; i < row.Text.Length; i++)
		{
			TMP_Text tMP_Text = row.Text[i];
			RectTransform rectTransform = tMP_Text.rectTransform;
			float z = row.Label.transform.InverseTransformPoint(rectTransform.position).z;
			float magnitude = row.Label.transform.InverseTransformVector(rectTransform.TransformVector(Vector3.right)).magnitude;
			float magnitude2 = row.Label.transform.InverseTransformVector(rectTransform.TransformVector(Vector3.up)).magnitude;
			if (magnitude > 0f && magnitude2 > 0f)
			{
				rectTransform.localScale = new Vector3(rectTransform.localScale.x / magnitude, rectTransform.localScale.y / magnitude2, rectTransform.localScale.z);
			}
			Vector2 vector = (rectTransform.pivot = new Vector2(0.5f, 0.5f));
			Vector2 anchorMin = (rectTransform.anchorMax = vector);
			rectTransform.anchorMin = anchorMin;
			rectTransform.sizeDelta = new Vector2(LayoutWidth, rectTransform.sizeDelta.y);
			rectTransform.position = row.Label.transform.TransformPoint(new Vector3(0f, 0f, z));
			tMP_Text.margin = Vector4.zero;
			tMP_Text.color = (heading ? new Color(0.75f, 0.85f, 1f) : Color.white);
			tMP_Text.richText = true;
			tMP_Text.enableWordWrapping = true;
			tMP_Text.alignment = (heading ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
			tMP_Text.enableAutoSizing = false;
			tMP_Text.overflowMode = TextOverflowModes.Overflow;
			tMP_Text.fontSize = 100f;
			float y = tMP_Text.GetPreferredValues(CMText.IsChinese ? "国Ag" : "Ag", float.PositiveInfinity, float.PositiveInfinity).y;
			tMP_Text.fontSize = ((y > 0f) ? (100f * num / y) : (num * 10f));
			num2 = Mathf.Max(num2, tMP_Text.GetPreferredValues(content, LayoutWidth, float.PositiveInfinity).y);
			tMP_Text.havePropertiesChanged = true;
		}
		float num3 = Mathf.Max(num, num2) + LineHeight * fit * 0.35f;
		row.Label.SetSize(LayoutWidth, num3 + 0.05f);
		TMP_Text[] text = row.Text;
		for (int j = 0; j < text.Length; j++)
		{
			text[j].rectTransform.sizeDelta = new Vector2(LayoutWidth, num3);
		}
	}

	private void RefreshDisplayMetrics()
	{
		if (UICamera == null && Session.GameCreator != null)
		{
			UICamera = Session.GameCreator.UICamera;
		}
		if (UICamera == null)
		{
			return;
		}
		Rect pixelRect = UICamera.pixelRect;
		Vector3 vector = new Vector3(pixelRect.center.x, pixelRect.center.y, BrowserUiPlacement.Depth(UICamera));
		Vector3 vector2 = UICamera.ScreenToWorldPoint(vector);
		float magnitude = ((Vector2)(UICamera.WorldToScreenPoint(vector2 + Root.transform.TransformVector(Vector3.right)) - vector)).magnitude;
		float magnitude2 = ((Vector2)(UICamera.WorldToScreenPoint(vector2 + Root.transform.TransformVector(Vector3.up)) - vector)).magnitude;
		if (!(magnitude <= 0f) && !(magnitude2 <= 0f) && UICamera.pixelHeight > 0 && UICamera.pixelWidth > 0)
		{
			float num = BrowserHintsDisplay.ReadPixelScale(Time.unscaledTime, Screen.height);
			float num2 = 21f * num / magnitude2;
			float a = 294f * num;
			float num3 = Mathf.Max(0.05f, Mathf.Min(3.4f, Mathf.Min(a, (float)UICamera.pixelWidth * 0.9f) / magnitude - Panel.Padding));
			float num4 = (float)UICamera.pixelHeight * 0.9f / magnitude2;
			Rect pixelRect2 = UICamera.pixelRect;
			if (!Mathf.Approximately(LineHeight, num2) || !Mathf.Approximately(LayoutWidth, num3) || !Mathf.Approximately(MaximumHeight, num4) || !Mathf.Approximately(PixelScale, num) || !(pixelRect2 == Viewport) || !(Vector2.Distance(AnchorPixels, vector) <= 0.5f))
			{
				LayoutDirty = true;
				LineHeight = num2;
				LayoutWidth = num3;
				MaximumHeight = num4;
				PixelScale = num;
				Viewport = pixelRect2;
				AnchorPixels = vector;
			}
		}
	}

	private void KeepInViewport()
	{
		if (!(UICamera == null) && !(Viewport.width <= 0f) && !(Viewport.height <= 0f))
		{
			Bounds boundingBox = Panel.BoundingBox;
			Vector2 lhs = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
			Vector2 lhs2 = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
			for (int i = 0; i < 4; i++)
			{
				Vector3 position = Root.transform.TransformPoint(new Vector3(((i & 1) == 0) ? boundingBox.min.x : boundingBox.max.x, ((i & 2) == 0) ? boundingBox.min.y : boundingBox.max.y, boundingBox.center.z));
				Vector2 rhs = UICamera.WorldToScreenPoint(position);
				lhs = Vector2.Min(lhs, rhs);
				lhs2 = Vector2.Max(lhs2, rhs);
			}
			float num = 8f * PixelScale;
			float x = Mathf.Max(0f, Viewport.xMin + num - lhs.x) - Mathf.Max(0f, lhs2.x - Viewport.xMax + num);
			float y = Mathf.Max(0f, Viewport.yMin + num - lhs.y) - Mathf.Max(0f, lhs2.y - Viewport.yMax + num);
			Vector3 vector = UICamera.WorldToScreenPoint(Root.transform.position);
			Root.transform.position = UICamera.ScreenToWorldPoint(vector + new Vector3(x, y, 0f));
		}
	}

	internal void PlaceBeside(Camera camera, Vector2 topRight)
	{
		if (!Disposed && Visible && !(Root == null) && Root.activeInHierarchy && !(camera == null))
		{
			UICamera = camera;
			Root.transform.localScale = AnchorScale;
			BrowserUiPlacement.Place(camera, Root.transform, Panel.BoundingBox, topRight, Vector2.one);
		}
	}

	internal void SetVisible(bool visible)
	{
		if (Disposed)
		{
			return;
		}
		if (Root == null)
		{
			Dispose();
			return;
		}
		Visible = visible;
		if (!visible)
		{
			Unsubscribe();
			BindingsDirty = true;
		}
		Root.SetActive(visible);
		if (visible)
		{
			Refresh(CurrentCardsPage);
		}
	}

	private void Unsubscribe()
	{
		if (InputSource != null)
		{
			InputSource.OnBindingChange -= BindingChanged;
			InputSource = null;
		}
	}

	public void Dispose()
	{
		if (!Disposed)
		{
			Disposed = true;
			Unsubscribe();
			if (Root != null)
			{
				Root.SetActive(value: false);
				UnityEngine.Object.Destroy(Root);
			}
			Rows.Clear();
			Modules.Modules.Clear();
		}
	}

	private static string Escape(string text)
	{
		return text.Replace("<", "＜").Replace(">", "＞");
	}
}
