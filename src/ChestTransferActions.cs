using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class ChestTransferActions
	{
		// Restocked units should not be sent straight back by Quick Stack. Inventory
		// stacks do not distinguish individual units, so reserve the added count on
		// the resulting player stack object for the current game session.
		private static readonly Dictionary<ItemDrop.ItemData, int> RestockedUnits =
			new Dictionary<ItemDrop.ItemData, int>();

		internal static bool QuickStack(InventoryGui gui, out int movedCount, out string reason)
		{
			movedCount = 0;
			if (SonicChestFiltersPlugin.Enabled == null || !SonicChestFiltersPlugin.Enabled.Value)
			{
				reason = "Sonic Chest Filters is disabled.";
				return false;
			}
			if ((Object)(object)gui == (Object)null || (Object)(object)Player.m_localPlayer == (Object)null)
			{
				reason = "Inventory is unavailable.";
				return false;
			}
			if (PlayerInventorySort.IsDragging(gui))
			{
				reason = "Cannot transfer items while dragging an item.";
				return false;
			}

			Inventory playerInventory = Player.m_localPlayer.GetInventory();
			if (playerInventory == null)
			{
				reason = "Player inventory is unavailable.";
				return false;
			}

			if (!PlayerInventorySort.TryGetMovableBackpackItems(playerInventory,
				out _, out reason))
				return false;

			Player player = Player.m_localPlayer;
			List<Container> containers = NearbyContainers.Get(player);
			List<Container> receivingContainers = new List<Container>();
			for (int i = 0; i < containers.Count; i++)
			{
				Container container = containers[i];
				if ((Object)(object)container == (Object)null)
					continue;
				try
				{
					if (!container.IsOwner())
						continue;
					Inventory chestInventory = container.GetInventory();
					if (chestInventory == null || chestInventory == playerInventory)
						continue;
					int movedHere = QuickStackIntoContainer(playerInventory, chestInventory);
					if (movedHere <= 0)
						continue;
					movedCount += movedHere;
					NotifyInventoriesChanged(playerInventory, chestInventory);
					receivingContainers.Add(container);
				}
				catch (System.Exception ex)
				{
					SonicChestFiltersPlugin.ModLogger?.LogWarning((object)("Quick Stack skipped a nearby container: " + ex.Message));
				}
			}

			if (receivingContainers.Count > 0)
				ItemLocate.HighlightContainers(receivingContainers);
			reason = movedCount == 0 ? "No eligible nearby chests could accept backpack items." : string.Empty;
			return true;
		}

		private static int QuickStackIntoContainer(Inventory playerInventory, Inventory chestInventory)
		{
			int movedCount = 0;
			if (!PlayerInventorySort.TryGetMovableBackpackItems(playerInventory,
				out List<ItemDrop.ItemData> playerItems, out _))
				return 0;

			for (int i = 0; i < playerItems.Count; i++)
			{
				ItemDrop.ItemData source = playerItems[i];
				if (source == null || source.m_shared == null || source.m_stack <= 0 ||
					source.m_shared.m_maxStackSize <= 1 || !playerInventory.GetAllItems().Contains(source))
					continue;

				int reserved = GetRestockedUnits(source);
				List<ItemDrop.ItemData> chestItems = chestInventory.GetAllItems();
				bool chestHasMatchingItem = false;
				for (int j = 0; j < chestItems.Count && source.m_stack > reserved; j++)
				{
					ItemDrop.ItemData target = chestItems[j];
					if (!ChestSort.CanStackTogether(source, target))
						continue;
					chestHasMatchingItem = true;
					int space = target.m_shared.m_maxStackSize - target.m_stack;
					int amount = Mathf.Min(space, source.m_stack - reserved);
					if (amount <= 0)
						continue;
					int before = source.m_stack;
					chestInventory.MoveItemToThis(playerInventory, source, amount,
						target.m_gridPos.x, target.m_gridPos.y);
					movedCount += Mathf.Max(0, before - source.m_stack);
				}
				// Like Nearby Crafting Fork, only place a remainder into empty slots
				// after this chest already had a compatible stack for the item.
				if (!chestHasMatchingItem)
					continue;
				while (source.m_stack > reserved)
				{
					Vector2i emptySlot = FindEmptySlot(chestInventory);
					if (emptySlot.x < 0)
						break;
					int amount = Mathf.Min(source.m_stack - reserved, source.m_shared.m_maxStackSize);
					int before = source.m_stack;
					chestInventory.MoveItemToThis(playerInventory, source, amount, emptySlot.x, emptySlot.y);
					int moved = Mathf.Max(0, before - source.m_stack);
					if (moved <= 0)
						break;
					movedCount += moved;
				}
			}
			return movedCount;
		}

		private static Vector2i FindEmptySlot(Inventory inventory)
		{
			for (int y = 0; y < inventory.GetHeight(); y++)
			{
				for (int x = 0; x < inventory.GetWidth(); x++)
				{
					if (inventory.GetItemAt(x, y) == null)
						return new Vector2i(x, y);
				}
			}
			return new Vector2i(-1, -1);
		}

		internal static bool Restock(InventoryGui gui, out int movedCount, out string reason)
		{
			movedCount = 0;
			if (!TryGetInventories(gui, out Inventory playerInventory, out Inventory chestInventory, out reason))
				return false;

			if (!PlayerInventorySort.TryGetMovableBackpackItems(playerInventory,
				out List<ItemDrop.ItemData> playerItems, out reason, includePinnedTargets: true))
				return false;

			if (SonicChestFiltersPlugin.PreferPinnedStacks == null ||
				SonicChestFiltersPlugin.PreferPinnedStacks.Value)
			{
				playerItems.Sort((a, b) =>
					InventoryPins.IsPinned(playerInventory, b).CompareTo(InventoryPins.IsPinned(playerInventory, a)));
			}

			for (int i = 0; i < playerItems.Count; i++)
			{
				ItemDrop.ItemData target = playerItems[i];
				if (target == null || target.m_shared == null)
					continue;
				int space = target.m_shared.m_maxStackSize - target.m_stack;
				if (space <= 0)
					continue;

				List<ItemDrop.ItemData> chestItems = chestInventory.GetAllItems();
				for (int j = 0; j < chestItems.Count && space > 0; j++)
				{
					ItemDrop.ItemData source = chestItems[j];
					if (!ChestSort.CanStackTogether(target, source))
						continue;
					int amount = Mathf.Min(space, source.m_stack);
					if (amount <= 0)
						continue;
					int before = target.m_stack;
					if (playerInventory.MoveItemToThis(chestInventory, source, amount,
						target.m_gridPos.x, target.m_gridPos.y))
					{
						int moved = Mathf.Max(0, target.m_stack - before);
						movedCount += moved;
						space -= moved;
						if (moved > 0)
							RestockedUnits[target] = GetRestockedUnits(target) + moved;
					}
				}
			}

			if (movedCount > 0)
				NotifyInventoriesChanged(playerInventory, chestInventory);
			reason = movedCount == 0 ? "No matching backpack stacks needed restocking from this chest." : string.Empty;
			return true;
		}

		private static int GetRestockedUnits(ItemDrop.ItemData item)
		{
			if (!RestockedUnits.TryGetValue(item, out int count))
				return 0;
			if (item == null || item.m_stack <= 0)
			{
				RestockedUnits.Remove(item);
				return 0;
			}
			count = Mathf.Clamp(count, 0, item.m_stack);
			RestockedUnits[item] = count;
			return count;
		}

		private static bool TryGetInventories(InventoryGui gui, out Inventory playerInventory,
			out Inventory chestInventory, out string reason)
		{
			playerInventory = null;
			chestInventory = null;
			reason = string.Empty;
			if (SonicChestFiltersPlugin.Enabled == null || !SonicChestFiltersPlugin.Enabled.Value)
			{
				reason = "Sonic Chest Filters is disabled.";
				return false;
			}
			if ((Object)(object)gui == (Object)null || (Object)(object)Player.m_localPlayer == (Object)null)
			{
				reason = "Inventory is unavailable.";
				return false;
			}
			if (PlayerInventorySort.IsDragging(gui))
			{
				reason = "Cannot transfer items while dragging an item.";
				return false;
			}

			Container container = GameAccess.Get<Container>(gui, "m_currentContainer");
			if ((Object)(object)container == (Object)null)
			{
				reason = "No chest is open.";
				return false;
			}
			if (!container.IsOwner())
			{
				reason = "Cannot transfer items: not the chest owner.";
				return false;
			}

			playerInventory = Player.m_localPlayer.GetInventory();
			chestInventory = container.GetInventory();
			if (playerInventory == null || chestInventory == null)
			{
				reason = "Inventory is unavailable.";
				return false;
			}
			return true;
		}

		private static void NotifyInventoriesChanged(Inventory playerInventory, Inventory chestInventory)
		{
			GameAccess.Call(playerInventory, "Changed", true, false);
			GameAccess.Call(chestInventory, "Changed", true, false);
		}
	}
}
