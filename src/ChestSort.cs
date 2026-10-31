using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class ChestSort
	{
		internal static void ResetSession() { }

		internal static void SortCurrent(InventoryGui gui)
		{
			if ((Object)(object)gui == (Object)null)
			{
				return;
			}

			if (IsDragging(gui))
			{
				Say("Cannot sort while dragging an item.");
				return;
			}

			Container container = GameAccess.Get<Container>(gui, "m_currentContainer");
			if ((Object)(object)container == (Object)null)
			{
				return;
			}

			if (!container.IsOwner())
			{
				Say("Cannot sort: not the chest owner.");
				return;
			}

			Inventory inventory = container.GetInventory();
			if (inventory == null)
			{
				return;
			}

			SortProfile profile = SortOptions.GetChestProfile();
			if (profile.MergeStacks)
				MergeStacks(inventory);
			List<ItemDrop.ItemData> items = new List<ItemDrop.ItemData>(inventory.GetAllItems());
			int width = inventory.GetWidth();
			int height = inventory.GetHeight();
			HashSet<long> pinnedSlots = new HashSet<long>();
			List<ItemDrop.ItemData> movable = new List<ItemDrop.ItemData>();
			for (int i = 0; i < items.Count; i++)
			{
				if (InventoryPins.IsPinned(items[i]))
					pinnedSlots.Add(SlotKey(items[i].m_gridPos.x, items[i].m_gridPos.y));
				else
					movable.Add(items[i]);
			}
			movable.Sort((a, b) => SortOptions.Compare(a, b, profile));

			int itemIndex = 0;
			for (int y = 0; y < height && itemIndex < movable.Count; y++)
			{
				for (int x = 0; x < width && itemIndex < movable.Count; x++)
				{
					if (pinnedSlots.Contains(SlotKey(x, y)))
						continue;
					movable[itemIndex++].m_gridPos = new Vector2i(x, y);
				}
			}

			GameAccess.Call(inventory, "Changed", true, false);
			if (SonicChestFiltersPlugin.DebugEnabled)
			{
				SonicChestFiltersPlugin.Debug($"Sorted {items.Count} item stacks ({SortOptions.Describe(profile)}; merge={profile.MergeStacks}).");
			}
		}

		private static void MergeStacks(Inventory inventory)
		{
			bool merged;
			do
			{
				merged = false;
				List<ItemDrop.ItemData> items = inventory.GetAllItems();
				for (int i = 0; i < items.Count && !merged; i++)
				{
					ItemDrop.ItemData target = items[i];
					if (InventoryPins.IsPinned(target))
						continue;
					int max = target.m_shared.m_maxStackSize;
					if (max <= 1 || target.m_stack >= max)
					{
						continue;
					}
					for (int j = i + 1; j < items.Count; j++)
					{
						ItemDrop.ItemData source = items[j];
						if (InventoryPins.IsPinned(source) || !CanStackTogether(target, source))
						{
							continue;
						}
						int space = max - target.m_stack;
						if (space <= 0)
						{
							break;
						}
						int move = Mathf.Min(space, source.m_stack);
						target.m_stack += move;
						source.m_stack -= move;
						if (source.m_stack <= 0)
						{
							inventory.RemoveItem(source);
						}
						merged = true;
						break;
					}
				}
			}
			while (merged);
		}

		private static long SlotKey(int x, int y)
		{
			return ((long)y << 32) | (uint)x;
		}

		internal static bool CanStackTogether(ItemDrop.ItemData source, ItemDrop.ItemData target)
		{
			if (source == null || target == null || source.m_shared == null || target.m_shared == null)
			{
				return false;
			}
			if (source.m_shared.m_name != target.m_shared.m_name
				|| source.m_quality != target.m_quality
				|| source.m_variant != target.m_variant
				|| source.m_worldLevel != target.m_worldLevel)
			{
				return false;
			}
			if (source.m_customData.Count != target.m_customData.Count)
			{
				return false;
			}
			foreach (KeyValuePair<string, string> pair in source.m_customData)
			{
				if (!target.m_customData.TryGetValue(pair.Key, out string value) || value != pair.Value)
				{
					return false;
				}
			}
			return true;
		}

		private static bool IsDragging(InventoryGui gui)
		{
			object dragGo = AccessToolsField(gui, "m_dragGo");
			if (dragGo is Object go && (Object)(object)go != (Object)null)
			{
				return true;
			}
			object dragItem = AccessToolsField(gui, "m_dragItem");
			return dragItem != null;
		}

		private static object AccessToolsField(object instance, string name)
		{
			return AccessTools.Field(instance.GetType(), name)?.GetValue(instance);
		}

		private static void Say(string message)
		{
			Player player = Player.m_localPlayer;
			if ((Object)(object)player != (Object)null)
			{
				((Character)player).Message((MessageHud.MessageType)2, message, 0, (Sprite)null, false);
				return;
			}
			if ((Object)(object)Chat.instance != (Object)null)
			{
				Chat.instance.AddString(message);
			}
		}
	}
}
