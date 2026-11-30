using System;
using System.Collections.Generic;
using System.Reflection;
using Jotunn.Entities;
using Jotunn.Managers;
using BepInEx.Bootstrap;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	/// <summary>
	/// Conservative player-inventory sorting. Known equipment-slot layouts are
	/// protected through their public APIs when available; unknown layouts fail closed.
	/// </summary>
	internal static class PlayerInventorySort
	{
		private const int VanillaRows = 4;
		private const int HotbarRows = 1;
		private const int VanillaColumns = 8;
		private const string EquipmentAndQuickSlotsGuid = "randyknapp.mods.equipmentandquickslots";
		private const string ExtraSlotsGuid = "shudnal.ExtraSlots";

		private static readonly HashSet<string> SlotLayoutPluginGuids = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
		{
			"Azumatt.AzuExtendedPlayerInventory",
			"shudnal.ExtraSlots",
			"shudnal.ExtraSlotsCustomSlots",
			"aedenthorn.ExtendedPlayerInventory",
			"com.bruce.valheim.comfyquickslots",
			"moreslots"
		};

		private static bool _commandRegistered;

		internal static void RegisterCommand()
		{
			if (_commandRegistered || CommandManager.Instance == null)
			{
				return;
			}

			string commandName = "sortplayer";
			int suffix = 0;
			while (HasCommand(commandName))
			{
				suffix++;
				commandName = "scf_sortplayer" + (suffix == 1 ? string.Empty : suffix.ToString());
			}

			CommandManager.Instance.AddConsoleCommand(new SortPlayerCommand(commandName));
			_commandRegistered = true;
		}

		private static bool HasCommand(string name)
		{
			var commands = CommandManager.Instance?.CustomCommands;
			if (commands == null)
			{
				return false;
			}

			for (int i = 0; i < commands.Count; i++)
			{
				if (string.Equals(commands[i].Name, name, StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}
			}

			return false;
		}

		internal static bool TrySort(InventoryGui gui, bool reverse, out string reason)
		{
			try
			{
				return TrySortCore(gui, reverse, out reason);
			}
			catch (Exception ex)
			{
				reason = "Player sorting stopped because inventory protection could not be verified.";
				SonicChestFiltersPlugin.ModLogger?.LogWarning((object)(reason + " " + ex.Message));
				return false;
			}
		}

		internal static bool TryGetMovableBackpackItems(Inventory inventory, out List<ItemDrop.ItemData> items, out string reason, bool includePinnedTargets = false)
		{
			items = new List<ItemDrop.ItemData>();
			reason = string.Empty;
			if (inventory == null)
			{
				reason = "Player inventory is unavailable.";
				return false;
			}

			try
			{
				if (!TryResolveSlotLayout("inventory transfer", out SlotLayoutAdapter slotAdapter, out reason))
					return false;

				int width = Math.Min(inventory.GetWidth(), slotAdapter == null ? VanillaColumns : slotAdapter.InventoryWidth);
				int lastRow = Math.Min(inventory.GetHeight(), slotAdapter == null ? VanillaRows : slotAdapter.VisibleRows);
				if (width <= 0 || lastRow <= HotbarRows)
				{
					reason = "Player inventory dimensions are invalid.";
					return false;
				}

				InventoryPins.MigrateLegacyPlayerPins(inventory);
				List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
				if (allItems == null)
					return true;
				for (int i = 0; i < allItems.Count; i++)
				{
					ItemDrop.ItemData item = allItems[i];
					if (item == null || item.m_equipped || item.m_gridPos.x < 0 || item.m_gridPos.x >= width ||
						item.m_gridPos.y < HotbarRows || item.m_gridPos.y >= lastRow ||
						(InventoryPins.IsPinned(inventory, item) && !includePinnedTargets))
						continue;
					if (slotAdapter != null && (slotAdapter.IsSpecialSlot(item.m_gridPos.x, item.m_gridPos.y) ||
						slotAdapter.IsSlotFavorited(item.m_gridPos.x, item.m_gridPos.y) ||
						slotAdapter.IsItemInSlot(item) || slotAdapter.IsItemProtected(item)))
						continue;
					items.Add(item);
				}
				return true;
			}
			catch (Exception ex)
			{
				items.Clear();
				reason = "Player inventory protection could not be verified; inventory transfer was skipped.";
				SonicChestFiltersPlugin.ModLogger?.LogWarning((object)(reason + " " + ex.Message));
				return false;
			}
		}

		internal static bool CanPinSlot(Inventory inventory, int x, int y)
		{
			if (inventory == null || x < 0 || y < HotbarRows ||
				!ReferenceEquals(inventory, Player.m_localPlayer == null ? null : Player.m_localPlayer.GetInventory()))
				return false;
			try
			{
				ItemDrop.ItemData item = inventory.GetItemAt(x, y);
				if (item != null && item.m_equipped)
					return false;
				if (!TryResolveSlotLayout("pinning", out SlotLayoutAdapter adapter, out _))
					return false;
				if (adapter != null)
				{
					int width = Math.Min(inventory.GetWidth(), adapter.InventoryWidth);
					int rows = Math.Min(inventory.GetHeight(), adapter.VisibleRows);
					return x < width && y < rows && !adapter.IsSpecialSlot(x, y) &&
						!adapter.IsSlotFavorited(x, y) && (item == null ||
							!adapter.IsItemInSlot(item) && !adapter.IsItemProtected(item));
				}
				return x < Math.Min(inventory.GetWidth(), VanillaColumns) &&
					y < Math.Min(inventory.GetHeight(), VanillaRows);
			}
			catch
			{
				return false;
			}
		}

		private static bool TrySortCore(InventoryGui gui, bool reverse, out string reason)
		{
			reason = string.Empty;
			if (SonicChestFiltersPlugin.Enabled == null || !SonicChestFiltersPlugin.Enabled.Value)
			{
				reason = "Sonic Chest Filters is disabled.";
				return false;
			}

			if ((Object)(object)gui == (Object)null || (Object)(object)Player.m_localPlayer == (Object)null)
			{
				reason = "Player inventory is unavailable.";
				return false;
			}

			if (IsDragging(gui))
			{
				reason = "Cannot sort while dragging an item.";
				return false;
			}

			if (!TryResolveSlotLayout("player sorting", out SlotLayoutAdapter slotAdapter, out reason))
			{
				return false;
			}

			Inventory inventory = Player.m_localPlayer.GetInventory();
			if (inventory == null)
			{
				reason = "Player inventory is unavailable.";
				return false;
			}
			InventoryPins.MigrateLegacyPlayerPins(inventory);

			int inventoryWidth = inventory.GetWidth();
			int gridHeight = inventory.GetHeight();
			int height = gridHeight;
			if (slotAdapter != null)
			{
				inventoryWidth = Math.Min(inventoryWidth, slotAdapter.InventoryWidth);
				height = Math.Min(height, slotAdapter.VisibleRows);
			}
			if (inventoryWidth <= 0 || height <= HotbarRows)
			{
				reason = "Player inventory dimensions are invalid.";
				return false;
			}

			// Without an expansion adapter, stay inside the known vanilla grid.
			// EquipmentAndQuickSlots and ExtraSlots expose grid-slot protection APIs;
			// with that verified adapter, ordinary extra backpack rows remain sortable.
			int width = slotAdapter != null ? inventoryWidth : Math.Min(inventoryWidth, VanillaColumns);
			int sortEndRow = slotAdapter != null ? height : Math.Min(height, VanillaRows);
			List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
			if (allItems == null || allItems.Count == 0)
			{
				return true;
			}

			List<ItemDrop.ItemData> movable = new List<ItemDrop.ItemData>();
			List<ItemDrop.ItemData> pinnedStackTargets = new List<ItemDrop.ItemData>();
			HashSet<long> occupiedProtectedSlots = new HashSet<long>();
			for (int y = HotbarRows; y < sortEndRow; y++)
			{
				for (int x = 0; x < width; x++)
				{
					if (InventoryPins.IsSlotPinned(inventory, x, y) || (slotAdapter != null &&
						(slotAdapter.IsSpecialSlot(x, y) || slotAdapter.IsSlotFavorited(x, y))))
					{
						occupiedProtectedSlots.Add(SlotKey(x, y));
					}
				}
			}

			for (int i = 0; i < allItems.Count; i++)
			{
				ItemDrop.ItemData item = allItems[i];
				if (item == null)
				{
					continue;
				}

				bool inSortableBackpack = item.m_gridPos.x >= 0 && item.m_gridPos.x < width &&
					item.m_gridPos.y >= HotbarRows && item.m_gridPos.y < sortEndRow;
				bool protectedBySlotMod = slotAdapter != null &&
					(slotAdapter.IsItemInSlot(item) || slotAdapter.IsItemProtected(item));
				if (!inSortableBackpack || item.m_equipped || protectedBySlotMod)
				{
					occupiedProtectedSlots.Add(SlotKey(item.m_gridPos.x, item.m_gridPos.y));
					continue;
				}
				if (InventoryPins.IsPinned(inventory, item))
				{
					occupiedProtectedSlots.Add(SlotKey(item.m_gridPos.x, item.m_gridPos.y));
					pinnedStackTargets.Add(item);
					continue;
				}

				movable.Add(item);
			}

			SortProfile profile = SortOptions.GetPlayerProfile();
			bool preferPinnedStacks = SonicChestFiltersPlugin.PreferPinnedStacks == null ||
				SonicChestFiltersPlugin.PreferPinnedStacks.Value;
			bool mergedStacks = profile.MergeStacks && MergeMovableStacks(inventory, movable,
				pinnedStackTargets, preferPinnedStacks);
			if (movable.Count < 2)
			{
				if (mergedStacks)
					GameAccess.Call(inventory, "Changed", true, false);
				return true;
			}

			if (reverse)
				profile.Descending = !profile.Descending;
			movable.Sort((a, b) => SortOptions.Compare(a, b, profile));

			List<Vector2i> targetSlots = new List<Vector2i>();
			for (int y = HotbarRows; y < sortEndRow; y++)
			{
				for (int x = 0; x < width; x++)
				{
					if (!occupiedProtectedSlots.Contains(SlotKey(x, y)))
					{
						targetSlots.Add(new Vector2i(x, y));
					}
				}
			}

			if (targetSlots.Count < movable.Count)
			{
				reason = "Player inventory has more movable items than safe backpack slots.";
				return false;
			}

			Vector2i[] originalPositions = new Vector2i[movable.Count];
			for (int i = 0; i < movable.Count; i++)
			{
				originalPositions[i] = movable[i].m_gridPos;
			}

			for (int i = 0; i < movable.Count; i++)
			{
				movable[i].m_gridPos = targetSlots[i];
			}

			try
			{
				GameAccess.Call(inventory, "Changed", true, false);
			}
			catch
			{
				for (int i = 0; i < movable.Count; i++)
				{
					movable[i].m_gridPos = originalPositions[i];
				}
				throw;
			}

			return true;
		}

		private static bool MergeMovableStacks(Inventory inventory, List<ItemDrop.ItemData> movable,
			List<ItemDrop.ItemData> pinnedTargets, bool preferPinnedTargets)
		{
			bool anyMerged = preferPinnedTargets && MergeIntoPinnedTargets(inventory, pinnedTargets, movable);
			bool merged;
			do
			{
				merged = false;
				for (int i = 0; i < movable.Count && !merged; i++)
				{
					ItemDrop.ItemData target = movable[i];
					int max = target.m_shared == null ? 1 : target.m_shared.m_maxStackSize;
					if (max <= 1 || target.m_stack >= max)
						continue;
					for (int j = i + 1; j < movable.Count; j++)
					{
						ItemDrop.ItemData source = movable[j];
						if (!ChestSort.CanStackTogether(target, source))
							continue;
						int move = Mathf.Min(max - target.m_stack, source.m_stack);
						target.m_stack += move;
						source.m_stack -= move;
						if (source.m_stack <= 0)
						{
							inventory.RemoveItem(source);
							movable.RemoveAt(j);
						}
						merged = anyMerged = true;
						break;
					}
				}
			}
			while (merged);
			if (!preferPinnedTargets)
				anyMerged |= MergeIntoPinnedTargets(inventory, pinnedTargets, movable);
			return anyMerged;
		}

		private static bool MergeIntoPinnedTargets(Inventory inventory, List<ItemDrop.ItemData> pinnedTargets,
			List<ItemDrop.ItemData> movable)
		{
			bool anyMerged = false;
			for (int i = 0; i < pinnedTargets.Count; i++)
			{
				ItemDrop.ItemData target = pinnedTargets[i];
				if (target == null || target.m_shared == null || target.m_shared.m_maxStackSize <= target.m_stack)
					continue;

				int space = target.m_shared.m_maxStackSize - target.m_stack;
				for (int j = 0; j < movable.Count && space > 0;)
				{
					ItemDrop.ItemData source = movable[j];
					if (!ChestSort.CanStackTogether(target, source))
					{
						j++;
						continue;
					}

					int move = Mathf.Min(space, source.m_stack);
					target.m_stack += move;
					source.m_stack -= move;
					space -= move;
					anyMerged = true;
					if (source.m_stack <= 0)
						inventory.RemoveItem(source);
					if (source.m_stack <= 0)
						movable.RemoveAt(j);
					else
						j++;
				}
			}
			return anyMerged;
		}

		internal static bool IsDragging(InventoryGui gui)
		{
			object dragObject = GameAccess.Get(gui, "m_dragGo");
			if (dragObject is GameObject gameObject && (Object)(object)gameObject != (Object)null)
			{
				return true;
			}

			return GameAccess.Get(gui, "m_dragItem") != null;
		}

		/// <summary>
		/// Resolves the player-inventory slot layout. Returns true with a null adapter for the
		/// vanilla layout, true with an adapter for a supported slot mod whose API is ready, and
		/// false (fail closed) for unsupported slot mods or when a supported API is unavailable.
		/// </summary>
		private static bool TryResolveSlotLayout(string action, out SlotLayoutAdapter adapter, out string reason)
		{
			adapter = null;
			reason = string.Empty;
			string modName;
			if (IsPluginLoaded(EquipmentAndQuickSlotsGuid))
			{
				modName = "EquipmentAndQuickSlots";
				adapter = GetCachedAdapter(modName, SlotLayoutAdapter.TryCreateEquipmentAndQuickSlots);
			}
			else if (IsPluginLoaded(ExtraSlotsGuid))
			{
				modName = "ExtraSlots";
				adapter = GetCachedAdapter(modName, SlotLayoutAdapter.TryCreateExtraSlots);
			}
			else if (TryGetLoadedSlotLayoutMod(out string unsupportedName))
			{
				reason = char.ToUpperInvariant(action[0]) + action.Substring(1) + " is paused while " +
					unsupportedName + " is loaded so its extra slots stay untouched.";
				return false;
			}
			else
			{
				return true;
			}

			if (adapter == null)
			{
				reason = modName + " slot API was not found or is incomplete; " + action + " was skipped.";
				return false;
			}
			if (!adapter.IsSlotApiReady())
			{
				reason = modName + " slot layout is not ready; " + action + " was skipped.";
				adapter = null;
				return false;
			}
			return true;
		}

		private static string _cachedAdapterMod;
		private static SlotLayoutAdapter _cachedAdapter;

		// Pin eligibility is checked per grid cell on every inventory refresh, so the
		// reflection lookup is done once per slot mod rather than per call.
		private static SlotLayoutAdapter GetCachedAdapter(string modName, Func<SlotLayoutAdapter> create)
		{
			if (_cachedAdapter == null || !string.Equals(_cachedAdapterMod, modName, StringComparison.Ordinal))
			{
				_cachedAdapter = create();
				_cachedAdapterMod = _cachedAdapter == null ? null : modName;
			}
			return _cachedAdapter;
		}

		private static bool TryGetLoadedSlotLayoutMod(out string modName)
		{
			modName = string.Empty;
			if (Chainloader.PluginInfos == null)
			{
				return false;
			}

			foreach (var entry in Chainloader.PluginInfos)
			{
				if (SlotLayoutPluginGuids.Contains(entry.Key))
				{
					modName = entry.Value.Metadata.Name;
					if (string.IsNullOrEmpty(modName))
					{
						modName = entry.Key;
					}
					return true;
				}
			}

			return false;
		}

		private static bool IsPluginLoaded(string guid)
		{
			return Chainloader.PluginInfos != null && Chainloader.PluginInfos.ContainsKey(guid);
		}

		private static long SlotKey(int x, int y)
		{
			return ((long)y << 32) | (uint)x;
		}

		private sealed class SlotLayoutAdapter
		{
			private readonly MethodInfo _isGridPositionASlot;
			private readonly MethodInfo _isItemInSlot;
			private readonly MethodInfo _isFavoritesReady;
			private readonly MethodInfo _isItemProtected;
			private readonly MethodInfo _isSlotFavorited;
			private readonly MethodInfo _getVisibleRows;
			private readonly MethodInfo _getInventoryWidth;

			private SlotLayoutAdapter(
				MethodInfo isGridPositionASlot,
				MethodInfo isItemInSlot,
				MethodInfo isFavoritesReady,
				MethodInfo isItemProtected,
				MethodInfo isSlotFavorited,
				MethodInfo getVisibleRows,
				MethodInfo getInventoryWidth)
			{
				_isGridPositionASlot = isGridPositionASlot;
				_isItemInSlot = isItemInSlot;
				_isFavoritesReady = isFavoritesReady;
				_isItemProtected = isItemProtected;
				_isSlotFavorited = isSlotFavorited;
				_getVisibleRows = getVisibleRows;
				_getInventoryWidth = getInventoryWidth;
			}

			internal int VisibleRows => InvokeInt(_getVisibleRows);

			// A null width getter means the slot mod keeps the inventory's own width.
			internal int InventoryWidth => _getInventoryWidth == null ? int.MaxValue : InvokeInt(_getInventoryWidth);

			internal static SlotLayoutAdapter TryCreateEquipmentAndQuickSlots()
			{
				Type slotsType = FindLoadedType("EquipmentAndQuickSlots.Slots");
				if (slotsType == null)
					return null;

				MethodInfo isGridPositionASlot = FindStaticMethod(slotsType, "IsGridPositionASlot", typeof(Vector2i));
				MethodInfo isItemInSlot = FindStaticMethod(slotsType, "IsItemInSlot", typeof(ItemDrop.ItemData));
				MethodInfo getVisibleRows = FindStaticMethod(slotsType, "get_VisibleRows");
				MethodInfo getInventoryWidth = FindStaticMethod(slotsType, "get_InventoryWidth");
				if (isGridPositionASlot == null || isItemInSlot == null || getVisibleRows == null || getInventoryWidth == null)
					return null;
				return Create(isGridPositionASlot, isItemInSlot, getVisibleRows, getInventoryWidth);
			}

			internal static SlotLayoutAdapter TryCreateExtraSlots()
			{
				// ExtraSlots keeps the inventory width and appends its slot rows below the
				// backpack; GetInventoryHeightPlayer is the backpack portion only.
				Type apiType = FindLoadedType("ExtraSlots.API");
				if (apiType == null)
					return null;

				MethodInfo isGridPositionASlot = FindStaticMethod(apiType, "IsGridPositionASlot", typeof(Vector2i));
				MethodInfo isItemInSlot = FindStaticMethod(apiType, "IsItemInSlot", typeof(ItemDrop.ItemData));
				MethodInfo getVisibleRows = FindStaticMethod(apiType, "GetInventoryHeightPlayer");
				if (isGridPositionASlot == null || isItemInSlot == null || getVisibleRows == null)
					return null;
				return Create(isGridPositionASlot, isItemInSlot, getVisibleRows, null);
			}

			private static SlotLayoutAdapter Create(MethodInfo isGridPositionASlot, MethodInfo isItemInSlot,
				MethodInfo getVisibleRows, MethodInfo getInventoryWidth)
			{
				Type favoritesType = FindLoadedType("ItemFavoriteFrameworkAPI.ItemFavorites");
				MethodInfo isFavoritesReady = favoritesType == null ? null : FindStaticMethod(favoritesType, "IsReady");
				MethodInfo isItemProtected = favoritesType == null ? null : FindStaticMethod(favoritesType, "IsProtected", typeof(ItemDrop.ItemData));
				MethodInfo isSlotFavorited = favoritesType == null ? null : FindStaticMethod(favoritesType, "IsSlotFavorited", typeof(int), typeof(int));
				if (isFavoritesReady == null || isItemProtected == null || isSlotFavorited == null)
				{
					isFavoritesReady = null;
					isItemProtected = null;
					isSlotFavorited = null;
				}

				return new SlotLayoutAdapter(isGridPositionASlot, isItemInSlot, isFavoritesReady,
					isItemProtected, isSlotFavorited, getVisibleRows, getInventoryWidth);
			}

			internal bool IsSlotApiReady()
			{
				return InventoryWidth > 0 && VisibleRows > HotbarRows;
			}

			internal bool IsSpecialSlot(int x, int y)
			{
				return InvokeBoolean(_isGridPositionASlot, new Vector2i(x, y));
			}

			internal bool IsItemInSlot(ItemDrop.ItemData item)
			{
				return InvokeBoolean(_isItemInSlot, item);
			}

			internal bool IsItemProtected(ItemDrop.ItemData item)
			{
				return FavoritesReady() && InvokeBoolean(_isItemProtected, item);
			}

			internal bool IsSlotFavorited(int x, int y)
			{
				return FavoritesReady() && InvokeBoolean(_isSlotFavorited, x, y);
			}

			private bool FavoritesReady()
			{
				if (_isFavoritesReady == null || _isItemProtected == null || _isSlotFavorited == null)
				{
					return false;
				}

				try
				{
					return InvokeBoolean(_isFavoritesReady);
				}
				catch
				{
					return false;
				}
			}

			private static Type FindLoadedType(string fullName)
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				for (int i = 0; i < assemblies.Length; i++)
				{
					Type type = assemblies[i].GetType(fullName, false);
					if (type != null)
					{
						return type;
					}
				}
				return null;
			}

			private static MethodInfo FindStaticMethod(Type type, string name, params Type[] parameterTypes)
			{
				return type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static,
					null, parameterTypes, null);
			}

			private static bool InvokeBoolean(MethodInfo method, params object[] args)
			{
				object result = method.Invoke(null, args);
				return result is bool value && value;
			}

			private static int InvokeInt(MethodInfo method)
			{
				object result = method.Invoke(null, null);
				return result is int value ? value : 0;
			}
		}

		private static void Say(string message, Terminal context)
		{
			if ((Object)(object)context != (Object)null)
			{
				context.AddString(message);
				return;
			}

			if ((Object)(object)Chat.instance != (Object)null)
			{
				Chat.instance.AddString(message);
			}
		}

		private sealed class SortPlayerCommand : ConsoleCommand
		{
			private readonly string _name;

			internal SortPlayerCommand(string name)
			{
				_name = name;
			}

			public override string Name => _name;

			public override string Help => "Sort movable player backpack items; hotbar, equipped items, EquipmentAndQuickSlots/ExtraSlots entries, and favorited slots are protected.";

			public override void Run(string[] args, Terminal context)
			{
				bool hasArgument = args != null && args.Length > 0;
				bool reverse = hasArgument && args.Length == 1 && string.Equals(args[0], "reverse", StringComparison.OrdinalIgnoreCase);
				if (hasArgument && !reverse)
				{
					Say("Usage: " + Name + " [reverse]", context);
					return;
				}

				if (TrySort(InventoryGui.instance, reverse, out string reason))
				{
					Say("Sorted movable player backpack items.", context);
					return;
				}

				Say(reason, context);
			}

			public override List<string> CommandOptionList()
			{
				return new List<string> { "reverse" };
			}
		}
	}
}
