using Kitchen;
using Kitchen.Modules;
using TMPro;
using UnityEngine;

namespace KitchenCardsManager;

internal sealed class BrowserLabel
{
	internal const float BackingPadding = 0.08f;

	private const float MeasurementFontSize = 100f;

	private readonly LabelElement Element;

	private readonly PanelElement Backing;

	private readonly TMP_Text[] Text;

	private readonly float Width;

	private readonly float Height;

	private readonly float LineHeight;

	private string Content;

	private int LanguageRevision = -1;

	private bool? Highlighted;

	internal GameObject GameObject => Element.gameObject;

	internal Transform Transform => Element.transform;

	internal IModule Module => Element;

	internal Bounds Bounds
	{
		get
		{
			if (!(Backing != null))
			{
				return Element.BoundingBox;
			}
			return Backing.BoundingBox;
		}
	}

	internal BrowserLabel(Transform parent, string name, Vector3 position, float width, float height, float lineHeight, TextAlignmentOptions alignment, bool backed)
	{
		Element = ModuleDirectory.Add<LabelElement>(parent, new Vector2(position.x, position.y));
		Element.name = name;
		Transform.localPosition = position;
		Element.SetStyle(ElementStyle.Default);
		Width = width;
		Height = height;
		LineHeight = lineHeight;
		Text = Element.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		TMP_Text[] text = Text;
		foreach (TMP_Text obj in text)
		{
			RectTransform rectTransform = obj.rectTransform;
			float z = Transform.InverseTransformPoint(rectTransform.position).z;
			float magnitude = Transform.InverseTransformVector(rectTransform.TransformVector(Vector3.right)).magnitude;
			float magnitude2 = Transform.InverseTransformVector(rectTransform.TransformVector(Vector3.up)).magnitude;
			if (magnitude > 0f && magnitude2 > 0f)
			{
				rectTransform.localScale = new Vector3(rectTransform.localScale.x / magnitude, rectTransform.localScale.y / magnitude2, rectTransform.localScale.z);
			}
			Vector2 vector = (rectTransform.pivot = new Vector2(0.5f, 0.5f));
			Vector2 anchorMin = (rectTransform.anchorMax = vector);
			rectTransform.anchorMin = anchorMin;
			rectTransform.position = Transform.TransformPoint(new Vector3(0f, 0f, z));
			rectTransform.sizeDelta = new Vector2(Width, Height);
			obj.margin = Vector4.zero;
			obj.color = Color.white;
			obj.richText = true;
			obj.enableWordWrapping = true;
			obj.alignment = alignment;
			obj.enableAutoSizing = false;
			obj.overflowMode = TextOverflowModes.Overflow;
		}
		if (backed)
		{
			Backing = ModuleDirectory.Add<PanelElement>(parent);
			Backing.name = name + " backing";
			Backing.Padding = 0.08f;
			Backing.SetTarget(null);
		}
	}

	internal void SetVisible(bool visible)
	{
		GameObject.SetActive(visible);
		if (Backing != null)
		{
			Backing.gameObject.SetActive(visible);
		}
	}

	internal void SetPosition(Vector3 position)
	{
		Transform.localPosition = position;
		RefreshBacking();
	}

	internal void SetHighlighted(bool highlighted)
	{
		if (Highlighted != highlighted)
		{
			Highlighted = highlighted;
			if (Backing != null)
			{
				Backing.SetColour(highlighted ? new Color(1f, 0.75f, 0.25f) : new Color(0.37f, 0.56f, 0.91f));
			}
		}
	}

	private void RefreshBacking()
	{
		if (Backing != null && GameObject.activeSelf)
		{
			Backing.SetTarget(Element);
		}
	}

	internal void SetLabel(string content)
	{
		if (content == null)
		{
			content = "";
		}
		int revision = CMText.Revision;
		if (Content == content && LanguageRevision == revision)
		{
			return;
		}
		if (LanguageRevision != revision)
		{
			CMText.ApplyFonts(Transform);
		}
		LanguageRevision = revision;
		Content = content;
		Element.SetLabel(content);
		Element.SetSize(Width, Height + 0.05f);
		TMP_Text[] text = Text;
		foreach (TMP_Text tMP_Text in text)
		{
			tMP_Text.rectTransform.sizeDelta = new Vector2(Width, Height);
			tMP_Text.fontSize = 100f;
			float y = tMP_Text.GetPreferredValues(CMText.IsChinese ? "国Ag" : "Ag", float.PositiveInfinity, float.PositiveInfinity).y;
			float num = Mathf.Min(LineHeight, Height * 0.9f);
			tMP_Text.fontSize = ((y > 0f) ? (100f * num / y) : (num * 10f));
			for (int j = 0; j < 5; j++)
			{
				float y2 = tMP_Text.GetPreferredValues(content, Width, float.PositiveInfinity).y;
				float num2 = Mathf.Min(1f, Height / Mathf.Max(0.001f, y2));
				if (num2 >= 1f)
				{
					break;
				}
				tMP_Text.fontSize *= Mathf.Min(0.95f, num2 * 0.98f);
			}
			tMP_Text.havePropertiesChanged = true;
		}
		RefreshBacking();
	}
}
