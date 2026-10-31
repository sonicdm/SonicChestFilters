using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class SortOptionsPanel
	{
		internal static GameObject Create(RectTransform parent, Vector2 anchor, Vector2 position, bool chest)
		{
			SortProfile profile = chest ? SortOptions.GetChestProfile() : SortOptions.GetPlayerProfile();
			float height = chest ? 208f : 178f;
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
			Button merge = chest ? CreateButton(panelRect, new Vector2(0f, -150f), 196f) : null;
			Button reset = CreateButton(panelRect, new Vector2(0f, chest ? -180f : -150f), 196f);
			if ((Object)(object)reset != (Object)null)
				SetLabel(reset, "Reset defaults");
			if ((Object)(object)primary == (Object)null || (Object)(object)secondary == (Object)null ||
				(Object)(object)tertiary == (Object)null ||
				(Object)(object)direction == (Object)null || (chest && (Object)(object)merge == (Object)null) ||
				(Object)(object)reset == (Object)null)
			{
				Object.Destroy(panel);
				return null;
			}

			UpdateLabels(direction, merge, chest);
			primary.onValueChanged.AddListener(index =>
			{
				if (chest) SortOptions.SetChestPrimary(index); else SortOptions.SetPlayerPrimary(index);
			});
			secondary.onValueChanged.AddListener(index =>
			{
				if (chest) SortOptions.SetChestSecondary(index); else SortOptions.SetPlayerSecondary(index);
			});
			tertiary.onValueChanged.AddListener(index =>
			{
				if (chest) SortOptions.SetChestTertiary(index); else SortOptions.SetPlayerTertiary(index);
			});
			direction.onClick.AddListener(() =>
			{
				if (chest) SortOptions.ToggleChestDescending(); else SortOptions.TogglePlayerDescending();
				UpdateLabels(direction, merge, chest);
			});
			reset.onClick.AddListener(() =>
			{
				if (chest)
					SortOptions.ResetChest();
				else
					SortOptions.ResetPlayer();
				SortProfile defaults = chest ? SortOptions.GetChestProfile() : SortOptions.GetPlayerProfile();
				primary.value = SortOptions.GetFieldOptionIndex(defaults.Primary);
				secondary.value = SortOptions.GetFieldOptionIndex(defaults.Secondary);
				tertiary.value = SortOptions.GetFieldOptionIndex(defaults.Tertiary);
				UpdateLabels(direction, merge, chest);
			});
			if (chest && (Object)(object)merge != (Object)null)
			{
				merge.onClick.AddListener(() =>
				{
					SortOptions.ToggleChestMergeStacks();
					UpdateLabels(direction, merge, chest);
				});
			}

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

		private static void UpdateLabels(Button direction, Button merge, bool chest)
		{
			SortProfile profile = chest ? SortOptions.GetChestProfile() : SortOptions.GetPlayerProfile();
			SetLabel(direction, profile.Descending ? "Order: Descending" : "Order: Ascending");
			if (chest && (Object)(object)merge != (Object)null)
				SetLabel(merge, profile.MergeStacks ? "Merge stacks: On" : "Merge stacks: Off");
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
