using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class ChestPanelUi
	{
		private const string FilterRootName = "SonicChestFilters_Root";

		private const float ToolbarHeight = 0f;

		private const float FilterPaneHeight = 78f;

		private static GameObject _root;

		private static Button _clearButton;
		private static Button _applyButton;

		private static Button _filterButton;

		private static Button _sortButton;

		private static Button _sortOptionsButton;

		private static Button _quickStackButton;

		private static Button _restockButton;

		private static GameObject _filterPane;

		private static GameObject _sortOptionsPane;

		private static InputField _filterInput;


		private static Container _boundContainer;

		private static bool _expanded;

		private static bool _filterPaneExpanded;

		internal static bool FilterFieldFocused =>
			(Object)(object)_filterInput != (Object)null && _filterInput.isFocused;

		internal static void EnsureControls(InventoryGui gui)
		{
			if ((Object)(object)gui == (Object)null || (Object)(object)gui.m_container == (Object)null)
			{
				return;
			}

			if (SonicChestFiltersPlugin.Enabled == null || !SonicChestFiltersPlugin.Enabled.Value)
			{
				DestroyControls(gui);
				return;
			}

			Container current = GameAccess.Get<Container>(gui, "m_currentContainer");
			if ((Object)(object)current == (Object)null)
			{
				return;
			}

			if ((Object)(object)_boundContainer != (Object)(object)current)
			{
				RestoreFrame(gui);
				DestroyWidgets();
			}

			if (GUIManager.Instance == null)
			{
				return;
			}

			if ((Object)(object)_root == (Object)null)
			{
				CreateToolbar(gui, current);
				_boundContainer = current;
			}

			ApplyFrameLayout(gui);
			if ((Object)(object)_filterPane == (Object)null && (Object)(object)_filterButton != (Object)null)
				CreateFilterPane(_root.GetComponent<RectTransform>());
			RefreshClearButton();
		}

		internal static void ResetFilterText()
		{
			ChestFilter.Clear();
			if ((Object)(object)_filterInput != (Object)null)
			{
				_filterInput.SetTextWithoutNotify(string.Empty);
			}
			RefreshClearButton();
			ChestFilter.Refresh();
		}

		internal static void DestroyControls()
		{
			DestroyControls(InventoryGui.instance);
		}

		internal static void DestroyControls(InventoryGui gui)
		{
			RestoreFrame(gui);
			DestroyWidgets();
			_boundContainer = null;
		}

		private static void CreateToolbar(InventoryGui gui, Container current)
		{
			RectTransform container = gui.m_container;
			_root = new GameObject(FilterRootName, typeof(RectTransform));
			_root.transform.SetParent(container, false);
			RectTransform rootRt = _root.GetComponent<RectTransform>();
			rootRt.anchorMin = new Vector2(0f, 1f);
			rootRt.anchorMax = new Vector2(1f, 1f);
			rootRt.pivot = new Vector2(0.5f, 1f);
			rootRt.sizeDelta = new Vector2(0f, ToolbarHeight);

			const float buttonWidth = 84f;
			Vector2 childAnchor = new Vector2(1f, 1f);

			if (SonicChestFiltersPlugin.EnableFilterBox == null || SonicChestFiltersPlugin.EnableFilterBox.Value)
			{
				GameObject filterGo = GUIManager.Instance.CreateButton(
					text: "Filter",
					parent: rootRt,
					anchorMin: childAnchor,
					anchorMax: childAnchor,
					position: new Vector2(42f, -16f),
					width: buttonWidth,
					height: 28f);
				if ((Object)(object)filterGo != (Object)null)
				{
					filterGo.name = "SonicChestFilters_FilterButton";
					_filterButton = filterGo.GetComponent<Button>();
					if ((Object)(object)_filterButton != (Object)null)
						_filterButton.onClick.AddListener(ToggleFilterPane);
				}
			}

			GameObject optionsGo = GUIManager.Instance.CreateButton(
				text: "Options",
				parent: rootRt,
				anchorMin: childAnchor,
				anchorMax: childAnchor,
				position: new Vector2(42f, -80f),
				width: buttonWidth,
				height: 28f);
			if ((Object)(object)optionsGo != (Object)null)
			{
				optionsGo.name = "SonicChestFilters_SortOptionsButton";
				_sortOptionsButton = optionsGo.GetComponent<Button>();
				_sortOptionsButton?.onClick.AddListener(ToggleSortOptionsPane);
				_sortOptionsPane = SortOptionsPanel.Create(rootRt, childAnchor, new Vector2(86f, -80f), true, current);
			}

			if (SonicChestFiltersPlugin.EnableSortButton == null || SonicChestFiltersPlugin.EnableSortButton.Value)
			{
				GameObject sortGo = GUIManager.Instance.CreateButton(
					text: ModLocalization.Translate(ModLocalization.Sort, "Sort"),
					parent: rootRt,
					anchorMin: childAnchor,
					anchorMax: childAnchor,
					position: new Vector2(42f, -48f),
					width: buttonWidth,
					height: 28f);
				if ((Object)(object)sortGo != (Object)null)
				{
					sortGo.name = "SonicChestFilters_Sort";
					_sortButton = sortGo.GetComponent<Button>();
					if ((Object)(object)_sortButton != (Object)null)
						_sortButton.onClick.AddListener(OnSortClicked);
				}
			}

			GameObject quickStackGo = GUIManager.Instance.CreateButton(
				text: "Quick Stack",
				parent: rootRt,
				anchorMin: childAnchor,
				anchorMax: childAnchor,
				position: new Vector2(42f, -112f),
				width: buttonWidth,
				height: 28f);
			if ((Object)(object)quickStackGo != (Object)null)
			{
				quickStackGo.name = "SonicChestFilters_QuickStack";
				_quickStackButton = quickStackGo.GetComponent<Button>();
				_quickStackButton?.onClick.AddListener(OnQuickStackClicked);
			}

			GameObject restockGo = GUIManager.Instance.CreateButton(
				text: "Restock",
				parent: rootRt,
				anchorMin: childAnchor,
				anchorMax: childAnchor,
				position: new Vector2(42f, -144f),
				width: buttonWidth,
				height: 28f);
			if ((Object)(object)restockGo != (Object)null)
			{
				restockGo.name = "SonicChestFilters_Restock";
				_restockButton = restockGo.GetComponent<Button>();
				_restockButton?.onClick.AddListener(OnRestockClicked);
			}

			ChestFilter.Clear();
			ChestSort.ResetSession();
		}

		private static void CreateFilterPane(RectTransform parent)
		{
			_filterPane = GUIManager.Instance.CreateWoodpanel(
				parent: parent,
				anchorMin: new Vector2(1f, 1f),
				anchorMax: new Vector2(1f, 1f),
				position: new Vector2(68f, -16f),
				width: 220f,
				height: FilterPaneHeight,
				draggable: false);
			if ((Object)(object)_filterPane == (Object)null)
				return;

			_filterPane.name = "SonicChestFilters_FilterPane";
			RectTransform paneRect = _filterPane.GetComponent<RectTransform>();
			paneRect.pivot = new Vector2(0f, 1f);
			RectTransform filterButtonRect = (Object)(object)_filterButton == (Object)null
				? null
				: _filterButton.GetComponent<RectTransform>();
			if (!FilterPopupCanvas.MoveToFrontCanvas(_filterPane, filterButtonRect, new Vector2(4f, -14f)))
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not place the chest filter pane on Jötunn's front canvas.");

			GameObject inputGo = GUIManager.Instance.CreateInputField(
				parent: paneRect,
				anchorMin: new Vector2(0.5f, 1f),
				anchorMax: new Vector2(0.5f, 1f),
				position: new Vector2(0f, -25f),
				contentType: InputField.ContentType.Standard,
				placeholderText: ModLocalization.Translate(ModLocalization.FilterPlaceholder, "Filter..."),
				fontSize: 16,
				width: 194f,
				height: 28f);
			if ((Object)(object)inputGo != (Object)null)
			{
				inputGo.name = "SonicChestFilters_FilterField";
				_filterInput = inputGo.GetComponent<InputField>();
				if ((Object)(object)_filterInput != (Object)null)
				{
					_filterInput.characterLimit = 64;
					_filterInput.SetTextWithoutNotify(ChestFilter.Query);
					_filterInput.onEndEdit.AddListener(ApplyFilterQuery);
					inputGo.AddComponent<FilterInputFocusHandler>().Bind(_filterInput);
				}
			}

			GameObject clearGo = GUIManager.Instance.CreateButton(
				text: ModLocalization.Translate(ModLocalization.Clear, "Clear"),
				parent: paneRect,
				anchorMin: new Vector2(0f, 0f),
				anchorMax: new Vector2(0f, 0f),
				position: new Vector2(48f, 17f),
				width: 72f,
				height: 28f);
			if ((Object)(object)clearGo != (Object)null)
			{
				clearGo.name = "SonicChestFilters_Clear";
				_clearButton = clearGo.GetComponent<Button>();
				if ((Object)(object)_clearButton != (Object)null)
					_clearButton.onClick.AddListener(OnClearClicked);
			}

			GameObject applyGo = GUIManager.Instance.CreateButton(
				text: "Apply",
				parent: paneRect,
				anchorMin: new Vector2(0f, 0f),
				anchorMax: new Vector2(0f, 0f),
				position: new Vector2(137f, 17f),
				width: 72f,
				height: 28f);
			if ((Object)(object)applyGo != (Object)null)
			{
				applyGo.name = "SonicChestFilters_Apply";
				_applyButton = applyGo.GetComponent<Button>();
				_applyButton?.onClick.AddListener(ApplyFilterFromButton);
			}

			_filterPane.SetActive(false);
		}

		private static void ToggleFilterPane()
		{
			if ((Object)(object)_filterPane == (Object)null)
				return;

			bool opening = !_filterPaneExpanded;
			if (opening)
			{
				PlayerInventoryPanelUi.CloseAdvancedPane();
				RectTransform filterButtonRect = (Object)(object)_filterButton == (Object)null
					? null
					: _filterButton.GetComponent<RectTransform>();
				FilterPopupCanvas.MoveToFrontCanvas(_filterPane, filterButtonRect, new Vector2(4f, -14f));
			}
			SetFilterPaneExpanded(opening);
			_filterPane.SetActive(_filterPaneExpanded);
			if (_filterPaneExpanded && (Object)(object)_sortOptionsPane != (Object)null)
				_sortOptionsPane.SetActive(false);
			if (_filterPaneExpanded)
				_filterInput?.ActivateInputField();
			else
				_filterInput?.DeactivateInputField();
		}

		internal static void CloseFilterPane()
		{
			if ((Object)(object)_filterPane != (Object)null)
				_filterPane.SetActive(false);
			SetFilterPaneExpanded(false);
			_filterInput?.DeactivateInputField();
		}

		private static void ToggleSortOptionsPane()
		{
			if ((Object)(object)_sortOptionsPane == (Object)null)
				return;
			if (_filterPaneExpanded)
			{
				SetFilterPaneExpanded(false);
				_filterPane.SetActive(false);
				_filterInput?.DeactivateInputField();
			}
			_sortOptionsPane.SetActive(!_sortOptionsPane.activeSelf);
		}

		private static void SetFilterPaneExpanded(bool expanded)
		{
			if (_filterPaneExpanded == expanded)
				return;
			_filterPaneExpanded = expanded;
		}

		private static void ApplyFrameLayout(InventoryGui gui)
		{
			if (!_expanded)
			{
				_expanded = true;
			}

			PositionToolbar(gui);
		}

		private static void RestoreFrame(InventoryGui gui)
		{
			if (!_expanded || (Object)(object)gui == (Object)null || (Object)(object)gui.m_container == (Object)null)
			{
				_expanded = false;
				return;
			}

			_filterPaneExpanded = false;
			_expanded = false;
		}

		private static void PositionToolbar(InventoryGui gui)
		{
			if ((Object)(object)_root == (Object)null)
			{
				return;
			}

			RectTransform container = gui.m_container;
			RectTransform rootRt = _root.GetComponent<RectTransform>();
			rootRt.anchorMin = new Vector2(0f, 1f);
			rootRt.anchorMax = new Vector2(1f, 1f);
			rootRt.pivot = new Vector2(0.5f, 1f);
			rootRt.offsetMin = new Vector2(10f, rootRt.offsetMin.y);
			rootRt.offsetMax = new Vector2(-10f, rootRt.offsetMax.y);

			float headerBottom = GetHeaderBottomLocalY(gui, container);
			Vector2 pos = rootRt.anchoredPosition;
			pos.y = LocalYToTopOffset(container, headerBottom) - 2f;
			rootRt.anchoredPosition = pos;

			Vector2 size = rootRt.sizeDelta;
			size.y = ToolbarHeight;
			rootRt.sizeDelta = size;
		}

		private static float LocalYToTopOffset(RectTransform container, float localY)
		{
			float height = container.rect.height;
			float pivotY = container.pivot.y;
			float topLocal = (1f - pivotY) * height;
			return localY - topLocal;
		}

		private static float GetHeaderBottomLocalY(InventoryGui gui, RectTransform container)
		{
			float lowest = float.PositiveInfinity;
			ConsiderHeader(gui.m_stackAllButton, container, ref lowest);
			ConsiderHeader(gui.m_takeAllButton, container, ref lowest);
			ConsiderHeader(gui.m_containerName, container, ref lowest);
			if (float.IsPositiveInfinity(lowest))
			{
				float height = container.rect.height;
				return (1f - container.pivot.y) * height - 36f;
			}
			return lowest;
		}

		private static void ConsiderHeader(Component component, RectTransform container, ref float lowest)
		{
			if ((Object)(object)component == (Object)null)
			{
				return;
			}
			RectTransform rt = component.GetComponent<RectTransform>();
			if ((Object)(object)rt == (Object)null || !rt.gameObject.activeInHierarchy)
			{
				return;
			}
			Vector3[] corners = new Vector3[4];
			rt.GetWorldCorners(corners);
			Vector3 bottomLeft = container.InverseTransformPoint(corners[0]);
			if (bottomLeft.y < lowest)
			{
				lowest = bottomLeft.y;
			}
		}

		private static RectTransform GetGridShiftTarget(InventoryGui gui)
		{
			InventoryGrid grid = GameAccess.Get<InventoryGrid>(gui, "m_containerGrid");
			if ((Object)(object)grid == (Object)null)
			{
				return null;
			}

			RectTransform gridRt = grid.GetComponent<RectTransform>();
			if ((Object)(object)gridRt != (Object)null && (Object)(object)gridRt != (Object)(object)gui.m_container)
			{
				return gridRt;
			}

			if ((Object)(object)grid.m_gridRoot != (Object)null && (Object)(object)grid.m_gridRoot != (Object)(object)gui.m_container)
			{
				return grid.m_gridRoot;
			}

			return null;
		}

		private static RectTransform FindBackground(RectTransform container)
		{
			if ((Object)(object)container == (Object)null)
			{
				return null;
			}

			Transform bkg = container.Find("Bkg");
			if ((Object)(object)bkg == (Object)null)
			{
				return null;
			}

			RectTransform bkgRt = bkg as RectTransform;
			if ((Object)(object)bkgRt == (Object)null || (Object)(object)bkgRt == (Object)(object)container)
			{
				return null;
			}

			return bkgRt;
		}

		private static void GrowDown(RectTransform rt, float extra)
		{
			if ((Object)(object)rt == (Object)null)
			{
				return;
			}

			if (!Mathf.Approximately(rt.anchorMin.y, rt.anchorMax.y))
			{
				Vector2 min = rt.offsetMin;
				min.y -= extra;
				rt.offsetMin = min;
				return;
			}

			float height = rt.rect.height;
			rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height + extra);
			rt.anchoredPosition += new Vector2(0f, -extra * (1f - rt.pivot.y));
		}

		private static void ShiftDown(RectTransform rt, float extra)
		{
			if ((Object)(object)rt == (Object)null)
			{
				return;
			}
			rt.anchoredPosition += new Vector2(0f, -extra);
		}

		private static void DestroyWidgets()
		{
			_filterInput?.DeactivateInputField();
			if ((Object)(object)_filterPane != (Object)null)
			{
				_filterPane.SetActive(false);
				Object.Destroy(_filterPane);
			}
			_filterInput = null;
			_clearButton = null;
			_applyButton = null;
			_filterButton = null;
			_sortButton = null;
			_sortOptionsButton = null;
			_quickStackButton = null;
			_restockButton = null;
			_filterPane = null;
			_sortOptionsPane = null;
			_filterPaneExpanded = false;
			if ((Object)(object)_root != (Object)null)
			{
				Object.Destroy(_root);
				_root = null;
			}
		}

		private static void OnClearClicked()
		{
			ResetFilterText();
		}

		private static void ApplyFilterFromButton()
		{
			ApplyFilterQuery((Object)(object)_filterInput == (Object)null ? string.Empty : _filterInput.text);
		}

		private static void ApplyFilterQuery(string query)
		{
			query = query ?? string.Empty;
			if (query == ChestFilter.Query)
				return;

			ChestFilter.SetQuery(query);
			RefreshClearButton();
			ChestFilter.Refresh();
		}

		private static void OnSortClicked()
		{
			ChestSort.SortCurrent(InventoryGui.instance);
			RefreshContainerGrid();
		}

		private static void OnQuickStackClicked()
		{
			if (ChestTransferActions.QuickStack(InventoryGui.instance, out int movedCount, out string reason))
			{
				SonicChestFiltersPlugin.ModLogger?.LogInfo((object)(movedCount > 0
					? "Quick stacked " + movedCount + " items into nearby chests."
					: reason));
				RefreshPlayerGrid();
				RefreshContainerGrid();
				return;
			}
			SonicChestFiltersPlugin.ModLogger?.LogWarning((object)reason);
		}

		private static void OnRestockClicked()
		{
			if (ChestTransferActions.Restock(InventoryGui.instance, out int movedCount, out string reason))
			{
				SonicChestFiltersPlugin.ModLogger?.LogInfo((object)(movedCount > 0
					? "Restocked " + movedCount + " items into matching backpack stacks."
					: reason));
				RefreshPlayerGrid();
				RefreshContainerGrid();
				return;
			}
			SonicChestFiltersPlugin.ModLogger?.LogWarning((object)reason);
		}

		private static void RefreshClearButton()
		{
			if ((Object)(object)_clearButton != (Object)null)
			{
				_clearButton.interactable = ChestFilter.HasQuery;
			}
		}

		private static void RefreshContainerGrid()
		{
			InventoryGui gui = InventoryGui.instance;
			InventoryGrid grid = GameAccess.Get<InventoryGrid>(gui, "m_containerGrid");
			if ((Object)(object)gui == (Object)null || (Object)(object)grid == (Object)null)
			{
				return;
			}
			Container container = GameAccess.Get<Container>(gui, "m_currentContainer");
			if ((Object)(object)container == (Object)null)
			{
				return;
			}
			Inventory inventory = container.GetInventory();
			if (inventory == null)
			{
				return;
			}

			ItemDrop.ItemData dragItem = GameAccess.Get<ItemDrop.ItemData>(gui, "m_dragItem");
			grid.UpdateInventory(inventory, Player.m_localPlayer, dragItem);
		}

		private static void RefreshPlayerGrid()
		{
			InventoryGui gui = InventoryGui.instance;
			InventoryGrid grid = GameAccess.Get<InventoryGrid>(gui, "m_playerGrid");
			if ((Object)(object)gui == (Object)null || (Object)(object)grid == (Object)null ||
				(Object)(object)Player.m_localPlayer == (Object)null)
				return;
			Inventory inventory = Player.m_localPlayer.GetInventory();
			if (inventory == null)
				return;
			ItemDrop.ItemData dragItem = GameAccess.Get<ItemDrop.ItemData>(gui, "m_dragItem");
			grid.UpdateInventory(inventory, Player.m_localPlayer, dragItem);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateContainer")]
	internal static class InventoryGui_UpdateContainer_Patch
	{
		private static void Postfix(InventoryGui __instance)
		{
			if ((Object)(object)__instance == (Object)null)
			{
				return;
			}
			if ((Object)(object)GameAccess.Get<Container>(__instance, "m_currentContainer") == (Object)null)
			{
				return;
			}
			ChestPanelUi.EnsureControls(__instance);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "CloseContainer")]
	internal static class InventoryGui_CloseContainer_Patch
	{
		private static void Prefix()
		{
			ChestPanelUi.CloseFilterPane();
		}

		private static void Postfix(InventoryGui __instance)
		{
			ChestFilter.Clear();
			ChestSort.ResetSession();
			ChestPanelUi.DestroyControls(__instance);
		}
	}

	[HarmonyPatch(typeof(InventoryGrid), "UpdateInventory")]
	internal static class InventoryGrid_UpdateInventory_Patch
	{
		private static void Postfix(InventoryGrid __instance, Inventory inventory)
		{
			InventoryGui gui = InventoryGui.instance;
			InventoryGrid containerGrid = GameAccess.Get<InventoryGrid>(gui, "m_containerGrid");
			InventoryGrid playerGrid = GameAccess.Get<InventoryGrid>(gui, "m_playerGrid");
			if ((Object)(object)gui == (Object)null)
			{
				return;
			}
			InventoryPinUi.Apply(__instance, inventory);
			if ((Object)(object)__instance == (Object)(object)containerGrid)
			{
				ChestFilter.ApplyToGrid(__instance, inventory);
			}
			else if ((Object)(object)__instance == (Object)(object)playerGrid)
			{
				PlayerInventoryFilter.ApplyToGrid(__instance, inventory);
			}
		}
	}

}
