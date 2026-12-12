using System;
using System.Collections.Generic;
using System.Linq;
using Controllers;
using Kitchen;
using Kitchen.Modules;
using KitchenCardsManager.Helpers;
using KitchenCardsManager.Patches;
using KitchenData;
using TMPro;
using UnityEngine;

namespace KitchenCardsManager;

public sealed class CardBrowserView : MonoBehaviour
{
	private sealed class Slot
	{
		internal UnlockCardElement Card;

		internal UnlockCardState State;

		internal int Id;

		internal int Language = -1;

		internal bool Bound;
	}

	private sealed class RunVisual
	{
		internal int Id;

		internal string Page;

		internal bool Removing;

		internal UnlockCardElement Card;

		internal Vector3 Origin;

		internal float Started;

		internal bool Completed;
	}

	private const int VisibleRows = 7;

	private const float RowLabelWidth = 2.2419999f;

	private const float RowLabelRight = -2f;

	private CardScrollerElement _owner;

	private BrowserOptions _options;

	private int _player;

	private bool _released;

	private Transform _cardParent;

	private Vector3 _originalParentPosition;

	private GameObject _visualRoot;

	private Transform _rowsRoot;

	private Transform _hudRoot;

	private Transform _headerRoot;

	private PanelElement _headerPanel;

	private readonly ModuleList _headerModules = new ModuleList
	{
		Padding = 0f
	};

	private Camera _uiCamera;

	private float _rowTitleHeight;

	private readonly List<Slot> _slots = new List<Slot>();

	private readonly List<BrowserLabel> _rowLabels = new List<BrowserLabel>();

	private readonly UnlockCardState[] _rowCardStates = new UnlockCardState[7];

	private BrowserPages _pages;

	private BrowserHintsPanel _hints;

	private RunVisual _runVisual;

	private Slot _selectedSlot;

	private SceneType _scene;

	private float _nextActiveRead;

	private int _autoAddRevision = -1;

	private readonly HashSet<int> _active = new HashSet<int>();

	private readonly List<int> _activeOrder = new List<int>();

	private BrowserLabel _heading;

	private BrowserLabel _summary;

	private BrowserLabel _details;

	private BrowserLabel _actions;

	private BrowserLabel _notice;

	private BrowserLabel _empty;

	private UnlockCardState _mainState;

	private int _catalogRevision = -1;

	private int _optionsRevision = -1;

	private int _languageRevision = -1;

	private int _viewsRevision = -1;

	private bool _dirty = true;

	private bool _armed;

	private int _lastInputFrame;

	private int _direction;

	private float _directionHeld;

	private float _nextStep;

	private string _detailText = "";

	private float _noticeUntil;

	private readonly HoldGesture _toggle = new HoldGesture();

	private readonly HoldGesture _auto = new HoldGesture();

	private readonly HoldGesture _run = new HoldGesture();

	internal Action OpenResult;

	private int _mainDrawLanguage = -1;

	private List<BrowserRow> _rows => _pages.Current.Rows;

	private int _row => _pages.Current.SelectedRow;

	internal bool HasHints => _hints != null;

	private BrowserEntry Selected
	{
		get
		{
			if (_rows.Count != 0)
			{
				return _rows[_row].Cards[_rows[_row].Selected];
			}
			return null;
		}
	}

	internal void Initialise(CardScrollerElement owner, int player)
	{
		_owner = owner;
		_player = player;
		_options = BrowserOptions.ForPlayer(player);
		_pages = _options.Pages;
		_cardParent = owner.Card.transform.parent;
		_rowTitleHeight = owner.Card.transform.InverseTransformPoint(owner.Card.Title.transform.position).y;
		PlayerPauseView componentInParent = owner.GetComponentInParent<PlayerPauseView>();
		if (componentInParent != null)
		{
			_uiCamera = componentInParent.UICamera;
		}
		_originalParentPosition = _cardParent.localPosition;
		_cardParent.localPosition = new Vector3(-0.22f, -2.3f, -4f);
		owner.Container.SetActive(value: false);
		foreach (UnlockCardElement item in owner.CardBank)
		{
			if (item != null)
			{
				item.Destroy();
			}
		}
		owner.CardBank.Clear();
		_visualRoot = new GameObject("Cards Manager Browser");
		_visualRoot.transform.SetParent(_cardParent, worldPositionStays: false);
		_visualRoot.transform.localScale = owner.Container.transform.localScale;
		Vector3 localPosition = owner.Container.transform.localPosition;
		localPosition.z = -3.5f;
		_visualRoot.transform.localPosition = localPosition;
		_rowsRoot = new GameObject("Card rows").transform;
		_rowsRoot.SetParent(_visualRoot.transform, worldPositionStays: false);
		_rowsRoot.localPosition = new Vector3(4.54f, 3f, 10f);
		_hudRoot = new GameObject("Browser controls").transform;
		_hudRoot.SetParent(_cardParent, worldPositionStays: false);
		_headerRoot = new GameObject("Browser page header").transform;
		_headerRoot.SetParent(_rowsRoot, worldPositionStays: false);
		_headerRoot.localPosition = new Vector3(-3.6f, 7f + _rowTitleHeight + 0.4f, -2.2f);
		_heading = Label(_headerRoot, "Current page", new Vector3(0f, 0.22f, 0f), 3.2f, 0.4f, 0.28f);
		_summary = Label(_headerRoot, "Page card count", new Vector3(0f, -0.17f, 0f), 3.2f, 0.24f, 0.2f);
		_headerModules.AddModule(_heading.Module, _heading.Transform.localPosition);
		_headerModules.AddModule(_summary.Module, _summary.Transform.localPosition);
		_headerPanel = ModuleDirectory.Add<PanelElement>(_headerRoot);
		_headerPanel.Padding = 0.06f;
		_headerPanel.SetTarget(null);
		_details = Label(_hudRoot, "Selected card state", new Vector3(-0.2f, -0.25f, -2f), 4.5f, 2f, 0.32f);
		_actions = Label(_hudRoot, "Hold progress", new Vector3(4.5f, 0.4f, -2f), 12f, 0.6f, 0.32f);
		_notice = Label(_hudRoot, "Result", new Vector3(4.5f, -1f, -2f), 12f, 1.25f, 0.32f);
		_empty = Label(_hudRoot, "Empty result", new Vector3(4.5f, 5.5f, -2f), 10f, 2f, 0.48f);
		for (int i = 0; i < 7; i++)
		{
			_rowLabels.Add(Label(_rowsRoot, "Group " + i, Vector3.zero, 2.2419999f, 0.36f, 0.26f, TextAlignmentOptions.Center, backed: true));
		}
		_mainState = new UnlockCardState(owner.Card);
		try
		{
			_hints = new BrowserHintsPanel(owner.transform.parent, player);
		}
		catch (Exception ex)
		{
			Main.LogWarning("Could not create card controls: " + ex);
		}
		AutoAddPresentation.Refresh();
		CardsManagerController.OperationCompleted += OperationCompleted;
		ReadActiveCards(force: true);
		Rebuild();
	}

	private static BrowserLabel Label(Transform parent, string name, Vector3 position, float width, float height, float lineHeight, TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool backed = false)
	{
		return new BrowserLabel(parent, name, position, width, height, lineHeight, alignment, backed);
	}

	private void LateUpdate()
	{
		if (_released || _headerRoot == null || !_headerRoot.gameObject.activeInHierarchy)
		{
			return;
		}
		if (_uiCamera == null && Session.GameCreator != null)
		{
			_uiCamera = Session.GameCreator.UICamera;
		}
		if (_uiCamera == null)
		{
			return;
		}
		Rect pixelRect = _uiCamera.pixelRect;
		if (pixelRect.width <= 0f || pixelRect.height <= 0f)
		{
			return;
		}
		KeepRowLabelsClearOfMarkers();
		_headerRoot.localScale = Vector3.one;
		_headerPanel.SetTarget(_headerModules);
		int num = Mathf.Min(7, _rows.Count);
		Rect rect;
		if (num > 0)
		{
			rect = BrowserUiPlacement.ScreenBounds(_uiCamera, _rowsRoot, _rowLabels[0].Bounds);
			for (int i = 1; i < num; i++)
			{
				Rect rect2 = BrowserUiPlacement.ScreenBounds(_uiCamera, _rowsRoot, _rowLabels[i].Bounds);
				rect = Rect.MinMaxRect(Mathf.Min(rect.xMin, rect2.xMin), Mathf.Min(rect.yMin, rect2.yMin), Mathf.Max(rect.xMax, rect2.xMax), Mathf.Max(rect.yMax, rect2.yMax));
			}
		}
		else
		{
			Vector2 vector = _uiCamera.WorldToScreenPoint(_rowsRoot.TransformPoint(new Vector3(-2f, 7f + _rowTitleHeight, 0f)));
			rect = new Rect(vector.x, vector.y, 0f, 0f);
		}
		float num2 = Mathf.Max(8f, pixelRect.height * 0.012f);
		Rect rect3 = BrowserUiPlacement.Place(_uiCamera, _headerRoot, _headerPanel.BoundingBox, new Vector2(rect.xMax, rect.yMax + num2), new Vector2(1f, 0f));
		_hints?.PlaceBeside(_uiCamera, new Vector2(Mathf.Min(rect3.xMin, rect.xMin) - num2, rect3.yMax));
		Vector3 position = _uiCamera.WorldToScreenPoint(_cardParent.position);
		position.z = BrowserUiPlacement.Depth(_uiCamera) + 2.2f;
		_hudRoot.position = _uiCamera.ScreenToWorldPoint(position);
	}

	private void KeepRowLabelsClearOfMarkers()
	{
		int num = Mathf.Min(7, _rows.Count);
		float num2 = -3.1209998f;
		float num3 = 0f;
		for (int i = 0; i < num; i++)
		{
			if (_rowCardStates[i] != null && _rowCardStates[i].TryGetAutoAddScreenBounds(_uiCamera, out var bounds))
			{
				BrowserLabel browserLabel = _rowLabels[i];
				Bounds bounds2 = browserLabel.Bounds;
				bounds2.center += Vector3.right * (num2 - browserLabel.Transform.localPosition.x);
				Rect rect = BrowserUiPlacement.ScreenBounds(_uiCamera, _rowsRoot, bounds2);
				Vector3 vector = _uiCamera.WorldToScreenPoint(_rowsRoot.TransformPoint(bounds2.center));
				float num4 = _uiCamera.WorldToScreenPoint(_rowsRoot.TransformPoint(bounds2.center + Vector3.right)).x - vector.x;
				if (!(num4 <= 0.001f))
				{
					float num5 = Mathf.Max(4f, bounds.width * 0.25f);
					num3 = Mathf.Max(num3, (rect.xMax + num5 - bounds.xMin) / num4);
				}
			}
		}
		for (int j = 0; j < num; j++)
		{
			BrowserLabel browserLabel2 = _rowLabels[j];
			Vector3 localPosition = browserLabel2.Transform.localPosition;
			if (!Mathf.Approximately(localPosition.x, num2 - num3))
			{
				localPosition.x = num2 - num3;
				browserLabel2.SetPosition(localPosition);
			}
		}
	}

	private void Update()
	{
		if (!_released && !(_owner == null))
		{
			if (!Application.isFocused || Time.frameCount - _lastInputFrame > 2)
			{
				CancelHolds();
				ClearRunVisual();
			}
			if (_scene != GameInfo.CurrentScene)
			{
				ClearRunVisual();
				ResetNavigation();
			}
			bool num = ReadActiveCards();
			AutoAddPresentation.Refresh();
			if (_optionsRevision != _options.Revision)
			{
				_optionsRevision = _options.Revision;
				_noticeUntil = (_options.ResultFailure ? 0f : (Time.unscaledTime + 10f));
				_dirty = true;
			}
			bool flag = _scene != GameInfo.CurrentScene || _catalogRevision != UnlockHelpers.CatalogRevision || _languageRevision != CMText.Revision || _viewsRevision != CardScrollerElement_Patch.ViewsRevision;
			if (num || flag)
			{
				Rebuild(!flag);
			}
			if (_autoAddRevision != AutoAddPresentation.Revision)
			{
				UpdateDetails();
				_dirty = true;
			}
			_hints?.Refresh(_pages.Current.IsCurrentRun);
			UpdateRunVisual();
			if (_dirty)
			{
				Draw();
			}
			if (_noticeUntil > 0f && Time.unscaledTime >= _noticeUntil)
			{
				_noticeUntil = 0f;
				_options.Notice = "";
				DrawNotice();
			}
			if (_options.ResultRequested && OpenResult != null)
			{
				_options.ResultRequested = false;
				CancelHolds();
				ClearRunVisual();
				OpenResult();
			}
		}
	}

	private bool ReadActiveCards(bool force = false)
	{
		List<ICard> allCurrentCards = GameInfo.AllCurrentCards;
		int num = allCurrentCards?.Count ?? 0;
		bool flag = num != _activeOrder.Count;
		if (!flag)
		{
			for (int i = 0; i < num; i++)
			{
				if ((allCurrentCards[i]?.CardID ?? 0) != _activeOrder[i])
				{
					flag = true;
					break;
				}
			}
		}
		if (!flag && !force && Time.unscaledTime < _nextActiveRead)
		{
			return false;
		}
		_nextActiveRead = Time.unscaledTime + 0.25f;
		HashSet<int> ids;
		bool flag2 = CardsManagerController.TryGetCurrentUnlockIds(out ids);
		if (allCurrentCards != null)
		{
			foreach (ICard item in allCurrentCards)
			{
				if (item != null && (!flag2 || !(item is Unlock)))
				{
					ids.Add(item.CardID);
				}
			}
		}
		bool result = !_active.SetEquals(ids);
		_active.Clear();
		_active.UnionWith(ids);
		_activeOrder.Clear();
		if (allCurrentCards != null)
		{
			foreach (ICard item2 in allCurrentCards)
			{
				_activeOrder.Add(item2?.CardID ?? 0);
			}
		}
		return result;
	}

	internal void ShowCurrentRun()
	{
		if (!_released && _pages != null && _pages.SelectCurrentRun())
		{
			CancelHolds();
			ClearRunVisual();
			ResetNavigation();
			_hints?.Refresh(currentCardsPage: true);
			UpdateDetails();
			_dirty = true;
			Draw();
		}
	}

	internal void Rebuild(bool preserveGesture = false)
	{
		if (_released || _owner == null || _pages == null)
		{
			return;
		}
		SaveSelection();
		string key = _pages.Current.Key;
		int? num = Selected?.Id;
		preserveGesture &= !_pages.Current.IsCurrentRun;
		_pages.Rebuild(_active, GameInfo.AllCurrentCards, GameInfo.CurrentScene == SceneType.Kitchen);
		if (!preserveGesture || key != _pages.Current.Key || num != Selected?.Id)
		{
			CancelHolds();
		}
		if (_runVisual != null && _runVisual.Page != _pages.Current.Key)
		{
			ClearRunVisual();
		}
		if (_languageRevision != CMText.Revision)
		{
			CMText.ApplyFonts(_hudRoot);
			foreach (BrowserLabel rowLabel in _rowLabels)
			{
				CMText.ApplyFonts(rowLabel.Transform);
			}
		}
		_scene = GameInfo.CurrentScene;
		_catalogRevision = UnlockHelpers.CatalogRevision;
		_languageRevision = CMText.Revision;
		_viewsRevision = CardScrollerElement_Patch.ViewsRevision;
		AutoAddPresentation.Refresh();
		_hints?.Refresh(_pages.Current.IsCurrentRun);
		UpdateDetails();
		_dirty = true;
		Draw();
	}

	private void EnsureSlots(int count)
	{
		while (_slots.Count < count)
		{
			UnlockCardElement unlockCardElement = UnityEngine.Object.Instantiate(_owner.Card, _rowsRoot, worldPositionStays: false);
			unlockCardElement.transform.localScale = Vector3.one;
			unlockCardElement.transform.localRotation = Quaternion.identity;
			unlockCardElement.gameObject.SetActive(value: true);
			_slots.Add(new Slot
			{
				Card = unlockCardElement,
				State = new UnlockCardState(unlockCardElement)
			});
		}
	}

	internal void Draw()
	{
		if (_released || _heading == null)
		{
			return;
		}
		AutoAddPresentation.Refresh();
		_autoAddRevision = AutoAddPresentation.Revision;
		_dirty = false;
		_selectedSlot = null;
		BrowserEntry selected = Selected;
		_heading.SetLabel(CMText.Choose("Page: ", "当前页：") + _pages.Current.Label);
		_summary.SetLabel(_rows.Sum((BrowserRow x) => x.Cards.Count) + CMText.Choose(" cards", " 张卡片"));
		_headerPanel.SetTarget(_headerModules);
		_empty.GameObject.SetActive(selected == null);
		_empty.SetLabel(CMText.Get("empty") + "\n" + Icon(Controls.Interact2) + " " + CMText.Choose("Switch page", "切换页面"));
		_owner.Card.gameObject.SetActive(selected != null);
		if (selected != null)
		{
			if (_owner.Card.CurrentCard != selected.Card || _mainDrawLanguage != CMText.Revision)
			{
				SetCard(_owner.Card, selected);
				_mainDrawLanguage = CMText.Revision;
			}
			if (selected.Unlock != null)
			{
				UnlockHelpers.SetColor(_owner.Card, UnlockHelpers.GetEnabledState(selected.Unlock) ? selected.Card.Colour : new Color(0.4f, 0.4f, 0.4f));
			}
			_mainState.UpdateAutoAdd(selected.Unlock);
		}
		_details.SetLabel(_detailText);
		int num = Mathf.Clamp(_row - 3, 0, Mathf.Max(0, _rows.Count - 7));
		int num2 = 0;
		for (int num3 = 0; num3 < 7; num3++)
		{
			int num4 = num + num3;
			BrowserLabel browserLabel = _rowLabels[num3];
			_rowCardStates[num3] = null;
			browserLabel.SetVisible(num4 < _rows.Count);
			if (num4 >= _rows.Count)
			{
				continue;
			}
			BrowserRow browserRow = _rows[num4];
			browserLabel.SetPosition(new Vector3(-3.1209998f, (float)num3 + 0.6f + _rowTitleHeight, -2.2f + (float)num3 * 0.68f));
			string text = browserRow.Label;
			string text2 = ((_pages.Current.Key == "vanilla") ? (CMText.Choose("Vanilla", "原版") + " / ") : (_pages.Current.Key.StartsWith("page:", StringComparison.Ordinal) ? (_pages.Current.Label + " / ") : ""));
			if (text2.Length > 0 && text.StartsWith(text2, StringComparison.Ordinal))
			{
				text = text.Substring(text2.Length);
			}
			string text3 = text + "  " + (browserRow.Selected + 1) + "/" + browserRow.Cards.Count;
			browserLabel.SetHighlighted(num4 == _row);
			browserLabel.SetLabel((num4 == _row) ? ("<color=#ffdf80>" + text3 + "</color>") : text3);
			EnsureSlots(num2 + browserRow.Cards.Count);
			for (int num5 = 0; num5 < browserRow.Cards.Count; num5++)
			{
				BrowserEntry browserEntry = browserRow.Cards[num5];
				Slot slot = _slots[num2++];
				if (num5 == browserRow.Selected)
				{
					_rowCardStates[num3] = slot.State;
				}
				if (!slot.Bound || slot.Id != browserEntry.Id || slot.Card.CurrentCard != browserEntry.Card || slot.Language != CMText.Revision)
				{
					SetCard(slot.Card, browserEntry);
					slot.Id = browserEntry.Id;
					slot.Language = CMText.Revision;
					slot.Bound = true;
				}
				slot.Card.gameObject.SetActive(value: true);
				int num6 = num5 - browserRow.Selected;
				Vector3 vector = new Vector3(0f, 30f, 0f);
				Vector3 localPosition = new Vector3(-0.25f, 0.6f, -0.9f) - vector + Quaternion.AngleAxis((float)num6 - (float)num3 * 0.33f, Vector3.back) * (vector + new Vector3(0f, num3, (float)num3 * 0.68f)) + new Vector3(0f, 0f, (float)num6 * -0.12f);
				if (num4 == _row && num5 == browserRow.Selected)
				{
					_selectedSlot = slot;
					float num7 = Mathf.Clamp01(_run.Elapsed / Threshold("AddRemoveHoldDuration", 3f));
					localPosition.y += (_pages.Current.IsCurrentRun ? (0.6f * (1f - num7)) : (0.6f + num7 * 0.4f));
				}
				slot.Card.transform.localPosition = localPosition;
				slot.Card.transform.localEulerAngles = new Vector3(0f, 0f, (float)(-num6) + (float)num3 * 0.33f);
				if (browserEntry.Unlock != null)
				{
					UnlockHelpers.SetColor(slot.Card, UnlockHelpers.GetEnabledState(browserEntry.Unlock) ? browserEntry.Card.Colour : new Color(0.4f, 0.4f, 0.4f));
				}
				slot.State.UpdateAutoAdd(browserEntry.Unlock);
				if (_runVisual != null && _runVisual.Page == _pages.Current.Key && _runVisual.Id == browserEntry.Id)
				{
					slot.Card.gameObject.SetActive(value: false);
				}
			}
		}
		for (int num8 = num2; num8 < _slots.Count; num8++)
		{
			_slots[num8].Card.gameObject.SetActive(value: false);
		}
		DrawActions();
		DrawNotice();
	}

	private static void SetCard(UnlockCardElement card, BrowserEntry entry)
	{
		card.SetUnlock(entry.Card);
		if (entry.Unlock != null)
		{
			card.Title.text = UnlockHelpers.GetDisplayName(entry.Unlock);
			if (string.IsNullOrWhiteSpace(entry.Unlock.Description))
			{
				card.Description.text = UnlockHelpers.GetDisplayDescription(entry.Unlock);
			}
		}
	}

	private void UpdateDetails()
	{
		BrowserEntry selected = Selected;
		if (selected == null)
		{
			_detailText = "";
			return;
		}
		if (selected.Unlock == null)
		{
			_detailText = CMText.Choose("This card can be viewed here but cannot be edited.", "此卡片可在这里查看，无法直接修改。");
			return;
		}
		Unlock unlock = selected.Unlock;
		string text = (UnlockHelpers.GetEnabledState(unlock) ? CMText.Get("enabled") : CMText.Get("disabled"));
		_detailText = text + " · " + CMText.Get("autoadd") + ": " + CMText.Get(UnlockHelpers.GetAutoAddState(unlock) ? "on" : "off") + (_active.Contains(selected.Id) ? ("\n" + CMText.Get("current")) : "");
		if (UnlockHelpers.GetAutoAddState(unlock))
		{
			_detailText = _detailText + "\n" + Escape(UnlockHelpers.GetAutoAddStatus(unlock));
		}
		else if (unlock.Requires != null && unlock.Requires.Count > 0)
		{
			_detailText = _detailText + "\n" + CMText.Get("requires") + ": " + string.Join(", ", unlock.Requires.Where((Unlock x) => x != null).Select(UnlockHelpers.GetDisplayName).Select(Escape));
		}
		SaveSelection();
	}

	private void DrawActions()
	{
		float num = 0f;
		string text = "";
		if (_toggle.Elapsed > 0f)
		{
			num = _toggle.Elapsed / Threshold("EnableDisableHoldDuration", 1.5f);
			text = CMText.Choose("Set row", "设置整行");
		}
		else if (_auto.Elapsed > 0f)
		{
			num = _auto.Elapsed / Threshold("AutoAddHoldDuration", 3f);
			text = CMText.Choose("Set auto-add row", "设置整行自动添加");
		}
		else if (_run.Elapsed > 0f)
		{
			num = _run.Elapsed / Threshold("AddRemoveHoldDuration", 3f);
			text = (_pages.Current.IsCurrentRun ? CMText.Choose("Remove card", "移除卡片") : CMText.Choose("Add card", "添加卡片"));
		}
		_actions.GameObject.SetActive(num > 0f);
		if (num > 0f)
		{
			_actions.SetLabel(text + "  " + Mathf.RoundToInt(Mathf.Clamp01(num) * 100f) + "%" + ((_run.Elapsed > 0f || Selected == null) ? "" : (" · " + _rows[_row].Cards.Count + CMText.Choose(" cards", " 张"))));
		}
	}

	private void DrawNotice()
	{
		string text = _options.Notice;
		if (string.IsNullOrEmpty(text))
		{
			text = ((!NetworkHelper.IsHost()) ? CMText.Get("host.only") : TurboModeResolver.Warning);
		}
		_notice.SetLabel(text ?? "");
	}

	internal bool Handle(InputState state)
	{
		if (_released)
		{
			return false;
		}
		_lastInputFrame = Time.frameCount;
		if (state.IsCancellingMenu)
		{
			CancelHolds();
			ClearRunVisual();
			return false;
		}
		if (state.InteractAction == ButtonState.Pressed)
		{
			CancelHolds();
			ClearRunVisual();
			ResetNavigation();
			_pages.Next();
			_hints?.Refresh(_pages.Current.IsCurrentRun);
			UpdateDetails();
			_dirty = true;
			return true;
		}
		if (Navigate(state))
		{
			return true;
		}
		bool flag = Down(state.GrabAction);
		bool flag2 = Down(state.StopMoving);
		bool flag3 = Down(state.SecondaryAction1);
		if (!_armed)
		{
			if (!flag && !flag2 && !flag3)
			{
				_armed = true;
			}
			return true;
		}
		if (Selected?.Unlock == null)
		{
			CancelHolds();
			return true;
		}
		if ((flag ? 1 : 0) + (flag2 ? 1 : 0) + (flag3 ? 1 : 0) > 1)
		{
			CancelHolds();
			return true;
		}
		float unscaledDeltaTime = Time.unscaledDeltaTime;
		HoldResult holdResult = _toggle.Tick(flag, state.GrabAction == ButtonState.Released, unscaledDeltaTime, Threshold("EnableDisableHoldDuration", 1.5f));
		HoldResult holdResult2 = _auto.Tick(flag2, state.StopMoving == ButtonState.Released, unscaledDeltaTime, Threshold("AutoAddHoldDuration", 3f));
		HoldResult num = _run.Tick(flag3, state.SecondaryAction1 == ButtonState.Released, unscaledDeltaTime, Threshold("AddRemoveHoldDuration", 3f));
		if (holdResult != HoldResult.None)
		{
			ApplyPreference(autoAdd: false, holdResult == HoldResult.Hold);
		}
		if (holdResult2 != HoldResult.None)
		{
			ApplyPreference(autoAdd: true, holdResult2 == HoldResult.Hold);
		}
		if (num == HoldResult.Hold)
		{
			ApplyRunChange();
		}
		if (flag || flag2 || flag3 || state.GrabAction == ButtonState.Released || state.StopMoving == ButtonState.Released || state.SecondaryAction1 == ButtonState.Released)
		{
			_dirty = true;
		}
		return true;
	}

	private bool Navigate(InputState state)
	{
		int num = (Down(state.MenuRight) ? 1 : (Down(state.MenuLeft) ? (-1) : (Down(state.MenuUp) ? 2 : (Down(state.MenuDown) ? (-2) : 0))));
		if (num == 0)
		{
			_direction = 0;
			_directionHeld = 0f;
			_nextStep = 0f;
			return false;
		}
		if (_rows.Count == 0)
		{
			return true;
		}
		bool flag = num != _direction;
		if (flag)
		{
			_direction = num;
			_directionHeld = 0f;
			_nextStep = 0.4f;
		}
		else
		{
			_directionHeld += Time.unscaledDeltaTime;
			if (_directionHeld >= _nextStep)
			{
				flag = true;
				_nextStep = _directionHeld + ((_directionHeld > 1.5f) ? 0.055f : 0.11f);
			}
		}
		CancelHolds();
		if (!flag)
		{
			return true;
		}
		ClearRunVisual();
		_pages.Move(num);
		UpdateDetails();
		_dirty = true;
		return true;
	}

	private void ApplyPreference(bool autoAdd, bool row)
	{
		Unlock unlock = Selected?.Unlock;
		if (unlock == null)
		{
			return;
		}
		bool flag = !(autoAdd ? UnlockHelpers.GetAutoAddState(unlock) : UnlockHelpers.GetEnabledState(unlock));
		IEnumerable<Unlock> enumerable2;
		if (!row)
		{
			IEnumerable<Unlock> enumerable = new Unlock[1] { unlock };
			enumerable2 = enumerable;
		}
		else
		{
			enumerable2 = from x in _rows[_row].Cards
				select x.Unlock into x
				where x != null
				select x;
		}
		IEnumerable<Unlock> cards = enumerable2;
		try
		{
			int num = CardPreferenceBatch.Set(cards, autoAdd, flag);
			ShowNotice((autoAdd ? CMText.Get("autoadd") : CMText.Choose("Card availability", "卡片启用状态")) + ": " + CMText.Get(flag ? "on" : "off") + " · " + num + CMText.Choose(" changed", " 张已更新"), failure: false);
			CardScrollerElement_Patch.InvalidateViews();
			UpdateDetails();
			_dirty = true;
		}
		catch (Exception ex)
		{
			Main.LogError(ex);
			CardScrollerElement_Patch.InvalidateViews();
			ShowNotice((ex is AggregateException) ? CMText.Choose("Settings could not be saved or fully restored. Check that the preferences file is writable.", "无法保存或完整恢复设置，请检查配置文件是否可写。") : CMText.Choose("Settings could not be saved. The change was cancelled.", "设置保存失败，已取消此次修改。"), failure: true);
		}
	}

	private void ApplyRunChange()
	{
		BrowserEntry selected = Selected;
		if (selected?.Unlock == null)
		{
			return;
		}
		ReadActiveCards(force: true);
		bool isCurrentRun = _pages.Current.IsCurrentRun;
		string statusMessage;
		bool flag = (isCurrentRun ? CardsManagerController.RemoveProgressionUnlock(selected.Id, out statusMessage) : CardsManagerController.AddProgressionUnlock(selected.Id, out statusMessage));
		if (flag)
		{
			_options.PendingIds.Add(selected.Id);
		}
		ShowNotice(statusMessage, !flag);
		if (flag)
		{
			try
			{
				CaptureRunVisual(selected.Id, isCurrentRun);
			}
			catch (Exception ex)
			{
				ClearRunVisual();
				Main.LogWarning("Could not create card operation animation: " + ex);
			}
		}
		CancelHolds();
	}

	private void CaptureRunVisual(int id, bool removing)
	{
		ClearRunVisual();
		Draw();
		if (_selectedSlot != null && !(_selectedSlot.Card == null))
		{
			UnlockCardElement unlockCardElement = UnityEngine.Object.Instantiate(_selectedSlot.Card, _rowsRoot, worldPositionStays: false);
			_runVisual = new RunVisual
			{
				Id = id,
				Page = _pages.Current.Key,
				Removing = removing,
				Card = unlockCardElement
			};
			unlockCardElement.name = "Cards Manager operation snapshot";
			unlockCardElement.gameObject.SetActive(value: true);
			_runVisual.Origin = unlockCardElement.transform.localPosition;
			_dirty = true;
		}
	}

	private void OperationCompleted(int id, bool success, string message)
	{
		if (_released)
		{
			return;
		}
		if (_runVisual != null && _runVisual.Id == id)
		{
			if (success && !_runVisual.Removing && _runVisual.Page == _pages.Current.Key && base.isActiveAndEnabled)
			{
				_runVisual.Completed = true;
				_runVisual.Started = Time.unscaledTime;
			}
			else
			{
				ClearRunVisual();
			}
		}
		if (success)
		{
			_nextActiveRead = 0f;
		}
	}

	private void UpdateRunVisual()
	{
		if (_runVisual == null || !_runVisual.Completed)
		{
			return;
		}
		if (_runVisual.Card == null)
		{
			ClearRunVisual();
			return;
		}
		float num = Mathf.Clamp01((Time.unscaledTime - _runVisual.Started) / 0.5f);
		_runVisual.Card.transform.localPosition = _runVisual.Origin + new Vector3(0f, 15f * num, 0f);
		if (num >= 1f)
		{
			ClearRunVisual();
		}
	}

	private void ClearRunVisual()
	{
		if (_runVisual != null)
		{
			if (_runVisual.Card != null)
			{
				UnityEngine.Object.Destroy(_runVisual.Card.gameObject);
			}
			_runVisual = null;
			_dirty = true;
		}
	}

	private void ShowNotice(string message, bool failure)
	{
		_options.SetResult(message, failure);
		_noticeUntil = (failure ? 0f : (Time.unscaledTime + 10f));
		DrawNotice();
	}

	private string Icon(string control)
	{
		try
		{
			BaseInputSource defaultInputSource = InputSourceIdentifier.DefaultInputSource;
			return GameData.Main.GlobalLocalisation.ControllerIcons.GetTMPIcon(defaultInputSource.GetCurrentController(_player), defaultInputSource.GetBindingName(_player, control));
		}
		catch
		{
			return "[" + Escape(control) + "]";
		}
	}

	private static bool Down(ButtonState state)
	{
		if (state != ButtonState.Held)
		{
			return state == ButtonState.Pressed;
		}
		return true;
	}

	private static float Threshold(string key, float fallback)
	{
		return Mathf.Clamp(Main.PrefManager?.Get<float>(key) ?? fallback, 0.1f, 10f);
	}

	private static string Escape(string value)
	{
		return CMText.Escape(value);
	}

	private void SaveSelection()
	{
		_pages?.SaveSelection();
	}

	private void ResetNavigation()
	{
		_direction = 0;
		_directionHeld = 0f;
		_nextStep = 0f;
	}

	internal void CancelHolds()
	{
		if (_toggle.Elapsed > 0f || _auto.Elapsed > 0f || _run.Elapsed > 0f)
		{
			_dirty = true;
		}
		_toggle.Cancel();
		_auto.Cancel();
		_run.Cancel();
		_armed = false;
	}

	private void OnEnable()
	{
		if (!_released && !(_owner == null))
		{
			if (_visualRoot != null)
			{
				_visualRoot.SetActive(value: true);
			}
			if (_hudRoot != null)
			{
				_hudRoot.gameObject.SetActive(value: true);
			}
			_hints?.SetVisible(visible: true);
			_dirty = true;
		}
	}

	private void OnDisable()
	{
		CancelHolds();
		ResetNavigation();
		ClearRunVisual();
		if (_visualRoot != null)
		{
			_visualRoot.SetActive(value: false);
		}
		if (_hudRoot != null)
		{
			_hudRoot.gameObject.SetActive(value: false);
		}
		_hints?.SetVisible(visible: false);
	}

	private void OnDestroy()
	{
		Release();
	}

	internal void Release()
	{
		if (_released)
		{
			return;
		}
		SaveSelection();
		_released = true;
		CancelHolds();
		ResetNavigation();
		ClearRunVisual();
		_hints?.Dispose();
		_hints = null;
		CardsManagerController.OperationCompleted -= OperationCompleted;
		CardScrollerElement_Patch.Detach(_owner);
		if (_visualRoot != null)
		{
			UnityEngine.Object.Destroy(_visualRoot);
		}
		if (_hudRoot != null)
		{
			UnityEngine.Object.Destroy(_hudRoot.gameObject);
		}
		if (_cardParent != null)
		{
			_cardParent.localPosition = _originalParentPosition;
		}
		if (_owner != null)
		{
			if (_owner.Card != null)
			{
				_owner.Card.gameObject.SetActive(value: true);
			}
			if (_owner.Container != null)
			{
				_owner.Container.SetActive(value: true);
			}
		}
		OpenResult = null;
	}
}
