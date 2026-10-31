using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class PlayerInventoryFilter
	{
		private static readonly Dictionary<Graphic, Color> OriginalColors = new Dictionary<Graphic, Color>();

		internal static string Query { get; private set; } = string.Empty;

		internal static bool HasQuery => !string.IsNullOrWhiteSpace(Query);

		internal static void SetQuery(string query)
		{
			Query = query ?? string.Empty;
			Refresh();
		}

		internal static void Clear()
		{
			Query = string.Empty;
			RestoreAll();
		}

		internal static void Refresh()
		{
			InventoryGui gui = InventoryGui.instance;
			if ((Object)(object)gui == (Object)null || (Object)(object)Player.m_localPlayer == (Object)null)
			{
				return;
			}

			InventoryGrid grid = GameAccess.Get<InventoryGrid>(gui, "m_playerGrid");
			Inventory inventory = Player.m_localPlayer.GetInventory();
			if ((Object)(object)grid != (Object)null && inventory != null)
			{
				ApplyToGrid(grid, inventory);
			}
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
				if ((Object)(object)element == (Object)null || (Object)(object)element.m_icon == (Object)null)
				{
					continue;
				}

				Graphic icon = element.m_icon;
				if (!OriginalColors.TryGetValue(icon, out Color original))
				{
					original = icon.color;
					OriginalColors[icon] = original;
				}

				if (!HasQuery || !element.m_used)
				{
					icon.color = original;
					continue;
				}

				ItemDrop.ItemData item = inventory.GetItemAt(element.Position.x, element.Position.y);
				bool matches = item == null || ItemMatch.ItemMatchesPattern(item, Query.Trim(), out _);
				icon.color = matches ? original : new Color(original.r * 0.28f, original.g * 0.28f, original.b * 0.28f, original.a);
			}
		}

		private static void RestoreAll()
		{
			foreach (KeyValuePair<Graphic, Color> entry in OriginalColors)
			{
				if ((Object)(object)entry.Key != (Object)null)
				{
					entry.Key.color = entry.Value;
				}
			}
			OriginalColors.Clear();
		}
	}
}
