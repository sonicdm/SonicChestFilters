using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class SortOptionsPanel
	{
		internal static GameObject Create(RectTransform parent, Vector2 anchor, Vector2 position, bool chest, Container chestContainer = null)
		{
			SortProfile profile = chest ? SortOptions.GetChestProfile(chestContainer) : SortOptions.GetPlayerProfile();
			float height = 208f;
			GameObject panel = GUIManager.Instance.CreateWoodpanel(
				parent: parent,
				anchorMin: anchor,
				anchorMax: anchor,
				position: position,
				width: 220f,
				height: height,
				draggable: false);
			if ((Object)(object)panel == (Object)null)
				return null;

			panel.name = chest ? "SonicChestFilters_ChestSortOptions" : "SonicChestFilters_PlayerSortOptions";
			RectTransform panelRect = panel.GetComponent<RectTransform>();
			panelRect.pivot = new Vector2(0f, 1f);

			Dropdown primary = CreateDropdown(panelRect, new Vector2(0f, -24f), "Primary: ", profile.Primary);
			Dropdown secondary = CreateDropdown(panelRect, new Vector2(0f, -56f), "Then: ", profile.Secondary);
			Dropdown tertiary = CreateDropdown(panelRect, new Vector2(0f, -88f), "Then #2: ", profile.Tertiary);
			Button direction = CreateButton(panelRect, new Vector2(0f, -120f), 196f);
			Toggle merge = CreateMergeToggle(panelRect);
			Button reset = CreateButton(panelRect, new Vector2(0f, -180f), 196f);
			if ((Object)(object)reset != (Object)null)
				SetLabel(reset, chest ? "Reset this chest" : "Reset defaults");
			if ((Object)(object)primary == (Object)null || (Object)(object)secondary == (Object)null ||
				(Object)(object)tertiary == (Object)null ||
				(Object)(object)direction == (Object)null || (Object)(object)merge == (Object)null ||
				(Object)(object)reset == (Object)null)
			{
				Object.Destroy(panel);
				return null;
			}

			UpdateLabels(direction, chest, chestContainer);
			merge.SetIsOnWithoutNotify(SortOptions.MergeStacksEnabled);
			primary.onValueChanged.AddListener(index =>
			{
				if (chest) SortOptions.SetChestPrimary(chestContainer, index); else SortOptions.SetPlayerPrimary(index);
			});
			secondary.onValueChanged.AddListener(index =>
			{
				if (chest) SortOptions.SetChestSecondary(chestContainer, index); else SortOptions.SetPlayerSecondary(index);
			});
			tertiary.onValueChanged.AddListener(index =>
			{
				if (chest) SortOptions.SetChestTertiary(chestContainer, index); else SortOptions.SetPlayerTertiary(index);
			});
			direction.onClick.AddListener(() =>
			{
				if (chest) SortOptions.ToggleChestDescending(chestContainer); else SortOptions.TogglePlayerDescending();
				UpdateLabels(direction, chest, chestContainer);
			});
			reset.onClick.AddListener(() =>
			{
				if (chest)
					SortOptions.ResetChest(chestContainer);
				else
					SortOptions.ResetPlayer();
				SortProfile defaults = chest ? SortOptions.GetChestProfile(chestContainer) : SortOptions.GetPlayerProfile();
				primary.value = SortOptions.GetFieldOptionIndex(defaults.Primary);
				secondary.value = SortOptions.GetFieldOptionIndex(defaults.Secondary);
				tertiary.value = SortOptions.GetFieldOptionIndex(defaults.Tertiary);
				UpdateLabels(direction, chest, chestContainer);
			});
			merge.onValueChanged.AddListener(value => SortOptions.SetMergeStacksEnabled(value));

			panel.SetActive(false);
			return panel;
		}

		private static Dropdown CreateDropdown(RectTransform parent, Vector2 position, string prefix, SortField selected)
		{
			GameObject dropdownGo = GUIManager.Instance.CreateDropDown(
				parent: parent,
				anchorMin: new Vector2(0.5f, 1f),
				anchorMax: new Vector2(0.5f, 1f),
				position: position,
				fontSize: 14,
				width: 196f,
				height: 26f);
			if ((Object)(object)dropdownGo == (Object)null)
				return null;

			dropdownGo.name = prefix.StartsWith("Primary") ? "SonicChestFilters_PrimarySortDropdown" : "SonicChestFilters_SecondarySortDropdown";
			Dropdown dropdown = dropdownGo.GetComponent<Dropdown>();
			if ((Object)(object)dropdown == (Object)null)
				return null;

			List<string> options = SortOptions.GetFieldLabels();
			for (int i = 0; i < options.Count; i++)
				options[i] = prefix + options[i];
			dropdown.AddOptions(options);
			dropdown.value = SortOptions.GetFieldOptionIndex(selected);
			dropdown.RefreshShownValue();
			return dropdown;
		}

		private static Button CreateButton(RectTransform parent, Vector2 position, float width)
		{
			GameObject buttonGo = GUIManager.Instance.CreateButton(
				text: string.Empty,
				parent: parent,
				anchorMin: new Vector2(0.5f, 1f),
				anchorMax: new Vector2(0.5f, 1f),
				position: position,
				width: width,
				height: 24f);
			return (Object)(object)buttonGo != (Object)null ? buttonGo.GetComponent<Button>() : null;
		}

		private static Toggle CreateMergeToggle(RectTransform parent)
		{
			GameObject toggleGo = GUIManager.Instance.CreateToggle(parent, 22f, 22f);
			if ((Object)(object)toggleGo == (Object)null)
				return null;

			toggleGo.name = "SonicChestFilters_MergeStacksToggle";
			toggleGo.transform.SetParent(parent, false);
			toggleGo.transform.localScale = Vector3.one;
			RectTransform rect = toggleGo.GetComponent<RectTransform>();
			rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
			rect.pivot = new Vector2(0.5f, 0.5f);
			rect.anchoredPosition = new Vector2(25f, -150f);
			rect.sizeDelta = new Vector2(22f, 22f);
			RectTransform background = toggleGo.transform.Find("Background") as RectTransform;
			if (background != null)
			{
				background.anchorMin = Vector2.zero;
				background.anchorMax = Vector2.one;
				background.offsetMin = Vector2.zero;
				background.offsetMax = Vector2.zero;
				RectTransform checkmark = background.Find("Checkmark") as RectTransform;
				if (checkmark != null)
				{
					checkmark.anchorMin = Vector2.zero;
					checkmark.anchorMax = Vector2.one;
					checkmark.offsetMin = Vector2.zero;
					checkmark.offsetMax = Vector2.zero;
				}
			}
			Toggle toggle = toggleGo.GetComponent<Toggle>();
			if ((Object)(object)toggle == (Object)null)
				return null;
			GUIManager.Instance.ApplyToogleStyle(toggle);
			GameObject labelGo = GUIManager.Instance.CreateText(
				text: "Stack on Sort",
				parent: parent,
				anchorMin: new Vector2(0.5f, 0.5f),
				anchorMax: new Vector2(0.5f, 0.5f),
				position: Vector2.zero,
				font: GUIManager.Instance.AveriaSerifBold,
				fontSize: 14,
				color: Color.white,
				outline: true,
				outlineColor: Color.black,
				width: 165f,
				height: 24f,
				addContentSizeFitter: false);
			if ((Object)(object)labelGo != (Object)null)
			{
				labelGo.name = "SonicChestFilters_MergeStacksLabel";
				labelGo.transform.SetParent(parent, false);
				labelGo.transform.localScale = Vector3.one;
				RectTransform labelRect = labelGo.GetComponent<RectTransform>();
				labelRect.anchorMin = labelRect.anchorMax = new Vector2(0f, 1f);
				labelRect.pivot = new Vector2(0f, 0.5f);
				labelRect.anchoredPosition = new Vector2(43f, -150f);
				labelRect.sizeDelta = new Vector2(160f, 24f);
				Text label = labelGo.GetComponent<Text>();
				if ((Object)(object)label != (Object)null)
					label.alignment = TextAnchor.MiddleLeft;
			}
			return toggle;
		}

		private static void UpdateLabels(Button direction, bool chest, Container chestContainer)
		{
			SortProfile profile = chest ? SortOptions.GetChestProfile(chestContainer) : SortOptions.GetPlayerProfile();
			SetLabel(direction, profile.Descending ? "Order: Descending" : "Order: Ascending");
		}

		private static void SetLabel(Button button, string text)
		{
			if ((Object)(object)button == (Object)null)
				return;
			Text label = button.GetComponentInChildren<Text>();
			if ((Object)(object)label != (Object)null)
				label.text = text;
		}
	}
}
