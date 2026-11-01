using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class PlayerInventoryPanelUi
	{
		private const string RootName = "SonicChestFilters_PlayerRoot";
		private const float ToolbarButtonWidth = 84f;
		private static GameObject _root;
		private static GameObject _advancedPane;
		private static GameObject _sortOptionsPane;
		private static InputField _searchField;
		private static Button _filterButton;
		private static Button _applyButton;
		private static Button _sortButton;
		private static Button _sortOptionsButton;

		internal static bool FilterFieldFocused =>
			(Object)(object)_searchField != (Object)null && _searchField.isFocused;

		internal static void EnsureControls(InventoryGui gui)
		{
			if ((Object)(object)gui == (Object)null || (Object)(object)gui.m_player == (Object)null ||
				!gui.m_player.gameObject.activeInHierarchy || GUIManager.Instance == null ||
				SonicChestFiltersPlugin.Enabled == null || !SonicChestFiltersPlugin.Enabled.Value)
			{
				return;
			}

			if ((Object)(object)_root != (Object)null && _root.transform.parent != gui.m_player)
			{
				DestroyControls();
			}

			if ((Object)(object)_root != (Object)null)
			{
				return;
			}

			_root = new GameObject(RootName, typeof(RectTransform));
			_root.transform.SetParent(gui.m_player, false);
			RectTransform rootRect = _root.GetComponent<RectTransform>();
			rootRect.anchorMin = Vector2.zero;
			rootRect.anchorMax = Vector2.one;
			rootRect.offsetMin = Vector2.zero;
			rootRect.offsetMax = Vector2.zero;

			GameObject buttonGo = GUIManager.Instance.CreateButton(
				text: "Filter",
				parent: rootRect,
				anchorMin: new Vector2(1f, 1f),
				anchorMax: new Vector2(1f, 1f),
				position: new Vector2(42f, -205f),
				width: ToolbarButtonWidth,
				height: 28f);
			if ((Object)(object)buttonGo == (Object)null)
			{
				DestroyControls();
				return;
			}

			buttonGo.name = "SonicChestFilters_PlayerFilterButton";
			_filterButton = buttonGo.GetComponent<Button>();
			_filterButton?.onClick.AddListener(ToggleAdvancedPane);

			GameObject sortGo = GUIManager.Instance.CreateButton(
				text: "Sort",
				parent: rootRect,
				anchorMin: new Vector2(1f, 1f),
				anchorMax: new Vector2(1f, 1f),
				position: new Vector2(42f, -237f),
				width: ToolbarButtonWidth,
				height: 28f);
			if ((Object)(object)sortGo != (Object)null)
			{
				sortGo.name = "SonicChestFilters_PlayerSortButton";
				_sortButton = sortGo.GetComponent<Button>();
				_sortButton?.onClick.AddListener(SortPlayerInventory);
			}

			GameObject optionsGo = GUIManager.Instance.CreateButton(
				text: "Options",
				parent: rootRect,
				anchorMin: new Vector2(1f, 1f),
				anchorMax: new Vector2(1f, 1f),
				position: new Vector2(42f, -269f),
				width: ToolbarButtonWidth,
				height: 28f);
			if ((Object)(object)optionsGo != (Object)null)
			{
				optionsGo.name = "SonicChestFilters_PlayerSortOptionsButton";
				_sortOptionsButton = optionsGo.GetComponent<Button>();
				_sortOptionsButton?.onClick.AddListener(ToggleSortOptionsPane);
				_sortOptionsPane = SortOptionsPanel.Create(rootRect, new Vector2(1f, 1f), new Vector2(62f, -269f), false);
			}

			CreateAdvancedPane(rootRect);
			_root.SetActive(true);
			SonicChestFiltersPlugin.Debug("Player inventory filter controls created.");
		}

		internal static void DestroyControls()
		{
			if ((Object)(object)_advancedPane != (Object)null)
			{
				_advancedPane.SetActive(false);
				Object.Destroy(_advancedPane);
			}
			if ((Object)(object)_sortOptionsPane != (Object)null)
			{
				_sortOptionsPane.SetActive(false);
			}
			if ((Object)(object)_root != (Object)null)
			{
				Object.Destroy(_root);
			}
			_root = null;
			_advancedPane = null;
			_sortOptionsPane = null;
			_searchField = null;
			_filterButton = null;
			_applyButton = null;
			_sortButton = null;
			_sortOptionsButton = null;
			PlayerInventoryFilter.Clear();
		}

		private static void CreateAdvancedPane(RectTransform parent)
		{
			GameObject pane = GUIManager.Instance.CreateWoodpanel(
				parent: parent,
				anchorMin: new Vector2(1f, 1f),
				anchorMax: new Vector2(1f, 1f),
				position: new Vector2(62f, -205f),
				width: 220f,
				height: 70f,
				draggable: false);
			if ((Object)(object)pane == (Object)null)
			{
				return;
			}

			pane.name = "SonicChestFilters_PlayerAdvancedPane";
			_advancedPane = pane;
			RectTransform paneRect = pane.GetComponent<RectTransform>();
			paneRect.pivot = new Vector2(0f, 1f);
			if (!FilterPopupCanvas.MoveToFrontCanvas(pane))
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not place the player filter pane on Jötunn's front canvas.");

			GameObject inputGo = GUIManager.Instance.CreateInputField(
				parent: paneRect,
				anchorMin: new Vector2(0.5f, 1f),
				anchorMax: new Vector2(0.5f, 1f),
				position: new Vector2(0f, -25f),
				contentType: InputField.ContentType.Standard,
				placeholderText: "Search player inventory...",
				fontSize: 16,
				width: 194f,
				height: 28f);
			if ((Object)(object)inputGo != (Object)null)
			{
				inputGo.name = "SonicChestFilters_PlayerSearch";
				_searchField = inputGo.GetComponent<InputField>();
				if ((Object)(object)_searchField != (Object)null)
				{
					_searchField.SetTextWithoutNotify(PlayerInventoryFilter.Query);
					_searchField.onEndEdit.AddListener(ApplyQuery);
					inputGo.AddComponent<FilterInputFocusHandler>().Bind(_searchField);
				}
			}

			GameObject clearGo = GUIManager.Instance.CreateButton(
				text: "Clear",
				parent: paneRect,
				anchorMin: new Vector2(0f, 0f),
				anchorMax: new Vector2(0f, 0f),
				position: new Vector2(48f, 18f),
				width: 76f,
				height: 28f);
			if ((Object)(object)clearGo != (Object)null)
			{
				clearGo.name = "SonicChestFilters_PlayerClear";
				Button clearButton = clearGo.GetComponent<Button>();
				clearButton?.onClick.AddListener(ClearQuery);
			}

			GameObject applyGo = GUIManager.Instance.CreateButton(
				text: "Apply",
				parent: paneRect,
				anchorMin: new Vector2(0f, 0f),
				anchorMax: new Vector2(0f, 0f),
				position: new Vector2(139f, 18f),
				width: 76f,
				height: 28f);
			if ((Object)(object)applyGo != (Object)null)
			{
				applyGo.name = "SonicChestFilters_PlayerApply";
				_applyButton = applyGo.GetComponent<Button>();
				_applyButton?.onClick.AddListener(ApplyQueryFromButton);
			}

			pane.SetActive(false);
		}

		private static void ToggleAdvancedPane()
		{
			if ((Object)(object)_advancedPane != (Object)null)
			{
				bool opening = !_advancedPane.activeSelf;
				if (opening)
				{
					ChestPanelUi.CloseFilterPane();
					RectTransform filterButtonRect = (Object)(object)_filterButton == (Object)null
						? null
						: _filterButton.GetComponent<RectTransform>();
					FilterPopupCanvas.MoveToFrontCanvas(_advancedPane, filterButtonRect, new Vector2(-2f, -14f));
				}
				_advancedPane.SetActive(opening);
				if (_advancedPane.activeSelf)
				{
					if ((Object)(object)_sortOptionsPane != (Object)null)
						_sortOptionsPane.SetActive(false);
					_searchField?.ActivateInputField();
				}
				else
					_searchField?.DeactivateInputField();
			}
		}

		internal static void CloseAdvancedPane()
		{
			if ((Object)(object)_advancedPane != (Object)null)
				_advancedPane.SetActive(false);
			_searchField?.DeactivateInputField();
		}

		private static void ToggleSortOptionsPane()
		{
			if ((Object)(object)_sortOptionsPane == (Object)null)
				return;
			if ((Object)(object)_advancedPane != (Object)null && _advancedPane.activeSelf)
			{
				_advancedPane.SetActive(false);
				_searchField?.DeactivateInputField();
			}
			_sortOptionsPane.SetActive(!_sortOptionsPane.activeSelf);
		}

		private static void ClearQuery()
		{
			if ((Object)(object)_searchField != (Object)null)
			{
				_searchField.SetTextWithoutNotify(string.Empty);
			}
			PlayerInventoryFilter.Clear();
		}

		private static void ApplyQueryFromButton()
		{
			ApplyQuery((Object)(object)_searchField == (Object)null ? string.Empty : _searchField.text);
		}

		private static void ApplyQuery(string query)
		{
			query = query ?? string.Empty;
			if (query != PlayerInventoryFilter.Query)
				PlayerInventoryFilter.SetQuery(query);
		}

		private static void SortPlayerInventory()
		{
			if (PlayerInventorySort.TrySort(InventoryGui.instance, false, out string reason))
			{
				SonicChestFiltersPlugin.ModLogger?.LogInfo((object)"Sorted movable player backpack items from the inventory panel.");
				return;
			}
			SonicChestFiltersPlugin.ModLogger?.LogWarning((object)reason);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Show")]
	internal static class InventoryGui_Show_PlayerControls_Patch
	{
		private static void Postfix(InventoryGui __instance)
		{
			PlayerInventoryPanelUi.EnsureControls(__instance);
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Hide")]
	internal static class InventoryGui_Hide_PlayerControls_Patch
	{
		private static void Prefix()
		{
			PlayerInventoryPanelUi.CloseAdvancedPane();
			ChestPanelUi.CloseFilterPane();
		}

		private static void Postfix()
		{
			PlayerInventoryPanelUi.DestroyControls();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "Update")]
	internal static class InventoryGui_Update_PlayerControls_Patch
	{
		private static void Postfix(InventoryGui __instance)
		{
			PlayerInventoryPanelUi.EnsureControls(__instance);
		}
	}
}
