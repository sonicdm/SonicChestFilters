using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class ChestFilter
	{
		private sealed class ElementVisualState
		{
			internal readonly bool IconEnabled;
			internal readonly bool AmountEnabled;
			internal readonly bool QualityEnabled;
			internal readonly bool EquippedEnabled;
			internal readonly bool QueuedEnabled;
			internal readonly bool NoTeleportEnabled;
			internal readonly bool FoodEnabled;
			internal readonly bool DurabilityActive;
			internal readonly bool ButtonInteractable;
			internal readonly bool TooltipEnabled;
			internal readonly bool CanBeDroppedOn;

			internal ElementVisualState(InventoryElement element)
			{
				IconEnabled = IsEnabled(element.m_icon);
				AmountEnabled = IsEnabled(element.m_amount);
				QualityEnabled = IsEnabled(element.m_quality);
				EquippedEnabled = IsEnabled(element.m_equiped);
				QueuedEnabled = IsEnabled(element.m_queued);
				NoTeleportEnabled = IsEnabled(element.m_noteleport);
				FoodEnabled = IsEnabled(element.m_food);
				DurabilityActive = (Object)(object)element.m_durability != (Object)null && element.m_durability.gameObject.activeSelf;
				ButtonInteractable = (Object)(object)element.m_button != (Object)null && element.m_button.interactable;
				TooltipEnabled = (Object)(object)element.m_tooltip != (Object)null && element.m_tooltip.enabled;
				CanBeDroppedOn = element.m_canBeDroppedOn;
			}

			private static bool IsEnabled(Graphic graphic) =>
				(Object)(object)graphic != (Object)null && graphic.enabled;
		}

		private static readonly Dictionary<InventoryElement, ElementVisualState> HiddenElementStates =
			new Dictionary<InventoryElement, ElementVisualState>();

		internal static string Query { get; private set; } = string.Empty;

		internal static bool HasQuery => !string.IsNullOrWhiteSpace(Query);

		internal static void SetQuery(string query)
		{
			Query = query ?? string.Empty;
		}

		internal static void Clear()
		{
			Query = string.Empty;
		}

		internal static void Refresh()
		{
			InventoryGui gui = InventoryGui.instance;
			if ((Object)(object)gui == (Object)null)
				return;

			InventoryGrid grid = GameAccess.Get<InventoryGrid>(gui, "m_containerGrid");
			Container container = GameAccess.Get<Container>(gui, "m_currentContainer");
			Inventory inventory = (Object)(object)container != (Object)null ? container.GetInventory() : null;
			if ((Object)(object)grid != (Object)null && inventory != null)
				ApplyToGrid(grid, inventory);
		}

		internal static bool ItemIsVisible(ItemDrop.ItemData item)
		{
			if (!HasQuery)
			{
				return true;
			}
			if (item?.m_shared == null)
			{
				return true;
			}
			return ItemMatch.ItemMatchesPattern(item, Query.Trim(), out _);
		}

		internal static void ApplyToGrid(InventoryGrid grid, Inventory inventory)
		{
			if ((Object)(object)grid == (Object)null || inventory == null)
			{
				return;
			}

			List<InventoryElement> elements = AccessTools.Field(typeof(InventoryGrid), "m_elements")?.GetValue(grid) as List<InventoryElement>;
			if (elements == null)
			{
				return;
			}

			for (int i = 0; i < elements.Count; i++)
			{
				InventoryElement element = elements[i];
				if ((Object)(object)element == (Object)null)
				{
					continue;
				}

				if (!HasQuery || !element.m_used)
				{
					RestoreElement(element);
					continue;
				}

				ItemDrop.ItemData item = inventory.GetItemAt(element.Position.x, element.Position.y);
				if (ItemIsVisible(item))
				{
					RestoreElement(element);
					continue;
				}

				HideOccupied(element);
			}
		}

		private static void RestoreClickable(InventoryElement element)
		{
			if ((Object)(object)element.m_button != (Object)null)
			{
				element.m_button.interactable = true;
			}
		}

		private static void RestoreElement(InventoryElement element)
		{
			if (HiddenElementStates.TryGetValue(element, out ElementVisualState state))
			{
				SetGraphicEnabled(element.m_icon, state.IconEnabled);
				SetGraphicEnabled(element.m_amount, state.AmountEnabled);
				SetGraphicEnabled(element.m_quality, state.QualityEnabled);
				SetGraphicEnabled(element.m_equiped, state.EquippedEnabled);
				SetGraphicEnabled(element.m_queued, state.QueuedEnabled);
				SetGraphicEnabled(element.m_noteleport, state.NoTeleportEnabled);
				SetGraphicEnabled(element.m_food, state.FoodEnabled);
				if ((Object)(object)element.m_durability != (Object)null)
					element.m_durability.gameObject.SetActive(state.DurabilityActive);
				if ((Object)(object)element.m_button != (Object)null)
					element.m_button.interactable = state.ButtonInteractable;
				if ((Object)(object)element.m_tooltip != (Object)null)
					element.m_tooltip.enabled = state.TooltipEnabled;
				element.m_canBeDroppedOn = state.CanBeDroppedOn;
				HiddenElementStates.Remove(element);
				return;
			}

			RestoreClickable(element);
			if (element.m_used)
				RestoreTooltip(element);
		}

		private static void RestoreTooltip(InventoryElement element)
		{
			if ((Object)(object)element.m_tooltip != (Object)null)
			{
				element.m_tooltip.enabled = true;
			}
		}

		private static void HideOccupied(InventoryElement element)
		{
			if (!HiddenElementStates.ContainsKey(element))
				HiddenElementStates[element] = new ElementVisualState(element);

			SetGraphicEnabled(element.m_icon, false);
			SetGraphicEnabled(element.m_amount, false);
			SetGraphicEnabled(element.m_quality, false);
			SetGraphicEnabled(element.m_equiped, false);
			SetGraphicEnabled(element.m_queued, false);
			SetGraphicEnabled(element.m_noteleport, false);
			SetGraphicEnabled(element.m_food, false);
			if ((Object)(object)element.m_durability != (Object)null)
			{
				element.m_durability.gameObject.SetActive(false);
			}
			if ((Object)(object)element.m_button != (Object)null)
			{
				element.m_button.interactable = false;
			}
			element.m_canBeDroppedOn = false;
		}

		private static void SetGraphicEnabled(Graphic graphic, bool enabled)
		{
			if ((Object)(object)graphic != (Object)null)
			{
				graphic.enabled = enabled;
			}
		}
	}
}
