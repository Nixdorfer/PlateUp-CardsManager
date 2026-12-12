using System;
using System.Collections.Generic;
using Kitchen;
using Kitchen.Modules;
using KitchenData;
using TMPro;
using UnityEngine;

namespace KitchenCardsManager;

/// <summary>
/// Pictures for the cards window. Dishes use the game's dish icon snapshot (the same picture the game's
/// own dish grids use). Other cards are rendered as the game's 3D card face (title, icon and description
/// in the game language) with the snapshot camera, one card at a time, and cached per card and language.
/// </summary>
internal static class CardPictures
{
	internal enum Result
	{
		Ready,
		Pending,
		Failed
	}

	private static readonly Dictionary<long, Texture2D> Cache = new Dictionary<long, Texture2D>();

	private static readonly int NightFade = Shader.PropertyToID("_NightFade");

	private static readonly Vector3 RenderPosition = new Vector3(0f, -4000f, 0f);

	private static UnlockCardElement _element;

	private static int _elementFrame;

	private static Locale _elementLocale;

	private static bool _elementUnavailable;

	private static int _elementAttempts;

	internal static int RenderedCount { get; private set; }

	internal static string LastError { get; private set; } = "";

	private static long Key(int id, bool face)
	{
		return ((long)id << 8) | (face ? ((long)((int)Localisation.CurrentLocale & 0x7F)) : 0xFF);
	}

	internal static Result TryGet(Unlock unlock, out Texture2D texture, out bool isCardFace)
	{
		texture = null;
		isCardFace = false;
		if (unlock == null)
		{
			return Result.Failed;
		}
		if (unlock is Dish dish && dish.IconPrefab != null)
		{
			long key = Key(unlock.ID, face: false);
			if (Cache.TryGetValue(key, out texture) && texture != null)
			{
				return Result.Ready;
			}
			try
			{
				texture = PrefabSnapshot.GetSnapshot(dish.IconPrefab);
			}
			catch (Exception ex)
			{
				LastError = ex.Message;
				texture = null;
			}
			if (texture != null)
			{
				Cache[key] = texture;
				RenderedCount++;
				return Result.Ready;
			}
		}
		isCardFace = true;
		long key2 = Key(unlock.ID, face: true);
		if (Cache.TryGetValue(key2, out texture) && texture != null)
		{
			return Result.Ready;
		}
		if (!EnsureElement())
		{
			return _elementUnavailable ? Result.Failed : Result.Pending;
		}
		if (Time.frameCount - _elementFrame < 2)
		{
			// Give the fresh card element a frame to run Awake/Start (fonts, materials) first.
			return Result.Pending;
		}
		try
		{
			texture = RenderFace(unlock);
		}
		catch (Exception ex2)
		{
			LastError = ex2.Message;
			Main.LogWarning("Could not render card picture for " + unlock.ID + ": " + ex2.Message);
			texture = null;
		}
		if (texture == null)
		{
			return Result.Failed;
		}
		Cache[key2] = texture;
		RenderedCount++;
		return Result.Ready;
	}

	/// <summary>Starts preparing the card element so pictures can be rendered from the next frames on.</summary>
	internal static void Prepare()
	{
		EnsureElement();
	}

	private static bool EnsureElement()
	{
		if (_element != null && _elementLocale == Localisation.CurrentLocale)
		{
			return true;
		}
		if (_element != null)
		{
			UnityEngine.Object.Destroy(_element.gameObject);
			_element = null;
		}
		if (_elementUnavailable)
		{
			return false;
		}
		UnlockCardElement prefab = null;
		try
		{
			prefab = ModuleDirectory.Main?.GetPrefab<CardScrollerElement>()?.Card;
		}
		catch (Exception ex)
		{
			LastError = ex.Message;
		}
		if (prefab == null)
		{
			if (++_elementAttempts > 300)
			{
				_elementUnavailable = true;
				LastError = "card element prefab not found";
				Main.LogWarning("Card element prefab not found; the cards window will show colour swatches instead of card pictures.");
			}
			return false;
		}
		_element = UnityEngine.Object.Instantiate(prefab);
		_element.name = "Cards Manager picture card";
		UnityEngine.Object.DontDestroyOnLoad(_element.gameObject);
		_element.transform.position = RenderPosition;
		_element.transform.rotation = Quaternion.identity;
		_element.transform.localScale = Vector3.one;
		_element.gameObject.SetActive(value: true);
		_elementFrame = Time.frameCount;
		_elementLocale = Localisation.CurrentLocale;
		return true;
	}

	private static Texture2D RenderFace(Unlock unlock)
	{
		Transform transform = _element.transform;
		transform.position = RenderPosition;
		transform.rotation = Quaternion.identity;
		_element.SetUnlock((ICard)unlock);
		TMP_Text[] texts = _element.GetComponentsInChildren<TMP_Text>(includeInactive: false);
		foreach (TMP_Text text in texts)
		{
			text.ForceMeshUpdate();
		}
		Orient(transform);
		Bounds bounds;
		if (_element.Card != null)
		{
			bounds = _element.Card.bounds;
		}
		else
		{
			Renderer[] renderers = _element.GetComponentsInChildren<Renderer>();
			if (renderers.Length == 0)
			{
				return null;
			}
			bounds = renderers[0].bounds;
			for (int j = 1; j < renderers.Length; j++)
			{
				bounds.Encapsulate(renderers[j].bounds);
			}
		}
		float width = bounds.size.x;
		float height = bounds.size.z;
		if (width < 0.001f || height < 0.001f)
		{
			LastError = "card bounds are empty";
			return null;
		}
		int pixelHeight = 320;
		int pixelWidth = Mathf.Clamp(Mathf.RoundToInt(pixelHeight * width / height), 32, 640);
		Vector3 offset = transform.position - bounds.center;
		float fade = Shader.GetGlobalFloat(NightFade);
		Shader.SetGlobalFloat(NightFade, 0f);
		try
		{
			return Snapshot.RenderToTexture(pixelWidth, pixelHeight, _element.gameObject, width * 0.5f * 1.03f, height * 0.5f * 1.03f, -10f, 10f, offset).Snapshot;
		}
		finally
		{
			Shader.SetGlobalFloat(NightFade, fade);
		}
	}

	/// <summary>
	/// The snapshot camera looks straight down with +Z as "up". Turn the card so its title text faces
	/// that camera and reads upright, whatever orientation the prefab was authored in.
	/// </summary>
	private static void Orient(Transform root)
	{
		Transform title = ((_element.Title != null) ? _element.Title.transform : null);
		if (title == null)
		{
			return;
		}
		root.rotation = Quaternion.FromToRotation(title.forward, Vector3.down) * root.rotation;
		Vector3 up = title.up;
		up.y = 0f;
		if (up.sqrMagnitude < 0.0001f)
		{
			return;
		}
		up.Normalize();
		if (Vector3.Dot(up, Vector3.forward) < -0.999f)
		{
			root.rotation = Quaternion.AngleAxis(180f, Vector3.up) * root.rotation;
		}
		else
		{
			root.rotation = Quaternion.FromToRotation(up, Vector3.forward) * root.rotation;
		}
	}
}
