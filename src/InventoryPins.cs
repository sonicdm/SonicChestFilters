using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class InventoryPins
	{
		private const string ItemIdKey = "com.sonicdm.valheim.sonicchestfilters.pin_id";
		private const string LegacyPinKeyPrefix = "com.sonicdm.valheim.sonicchestfilters.pin.";
		private static PinState _activeState;

		internal static bool IsPinned(ItemDrop.ItemData item)
		{
			Player player = Player.m_localPlayer;
			Inventory inventory = (Object)(object)player == (Object)null ? null : player.GetInventory();
			if (inventory == null || item == null ||
				!ReferenceEquals(inventory.GetItemAt(item.m_gridPos.x, item.m_gridPos.y), item))
				return false;
			MigrateLegacyPlayerPins(inventory);
			return IsSlotPinned(inventory, item.m_gridPos.x, item.m_gridPos.y);
		}

		internal static bool IsPinned(Inventory inventory, ItemDrop.ItemData item)
		{
			return item != null && IsSlotPinned(inventory, item.m_gridPos.x, item.m_gridPos.y);
		}

		internal static bool IsSlotPinned(Inventory inventory, int x, int y)
		{
			if (!SonicChestFiltersPlugin.PinningEnabled || !IsPlayerInventory(inventory))
				return false;
			PinState state = GetActiveState();
			if (state == null)
				return false;
			return state.PinnedSlots.Contains(SlotKey(x, y));
		}

		internal static bool ToggleSlot(Inventory inventory, int x, int y)
		{
			if (!SonicChestFiltersPlugin.PinningEnabled || !IsPlayerInventory(inventory))
				return IsSlotPinned(inventory, x, y);
			PinState state = GetActiveState();
			if (state == null)
				return false;

			long key = SlotKey(x, y);
			if (!state.PinnedSlots.Remove(key))
			{
				if (!PlayerInventorySort.CanPinSlot(inventory, x, y))
					return false;
				state.PinnedSlots.Add(key);
			}
			SaveState(state);
			return state.PinnedSlots.Contains(key);
		}

		private static PinState GetActiveState()
		{
			Player player = Player.m_localPlayer;
			if ((Object)(object)player == (Object)null)
				return null;
			string characterName = player.GetPlayerName();
			if (string.IsNullOrWhiteSpace(characterName) || string.IsNullOrEmpty(SonicChestFiltersPlugin.PinDataDirectory))
				return null;
			if (_activeState != null && string.Equals(_activeState.CharacterName, characterName, StringComparison.Ordinal))
				return _activeState;

			string safeName = string.Empty;
			foreach (char c in characterName)
				safeName += char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_';
			if (safeName.Length > 32)
				safeName = safeName.Substring(0, 32);
			string nameHash;
			using (SHA256 sha = SHA256.Create())
			{
				byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(characterName));
				nameHash = BitConverter.ToString(hash, 0, 8).Replace("-", string.Empty);
			}

			string directory = Path.Combine(SonicChestFiltersPlugin.PinDataDirectory, "Pins");
			string filePath = Path.Combine(directory, safeName + "-" + nameHash + ".pins");
			HashSet<long> pinnedSlots = new HashSet<long>();
			HashSet<string> legacyItemIds = new HashSet<string>(StringComparer.Ordinal);
			try
			{
				if (File.Exists(filePath))
					foreach (string line in File.ReadAllLines(filePath))
						if (!string.IsNullOrWhiteSpace(line))
						{
							string[] parts = line.Trim().Split('|');
						if (parts.Length == 3 && parts[0] == "player" &&
							int.TryParse(parts[1], out int x) && int.TryParse(parts[2], out int y))
							pinnedSlots.Add(SlotKey(x, y));
						else
							legacyItemIds.Add(line.Trim());
						}
			}
			catch (Exception ex)
			{
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not load character pin data: " + ex.Message);
			}
			_activeState = new PinState(characterName, LegacyPinKeyPrefix + characterName, filePath, pinnedSlots, legacyItemIds);
			return _activeState;
		}

		internal static void MigrateLegacyPlayerPins(Inventory inventory)
		{
			if (!SonicChestFiltersPlugin.PinningEnabled || !IsPlayerInventory(inventory))
				return;

			PinState state = GetActiveState();
			if (state == null || state.LegacyMigrationComplete)
				return;
			bool changed = false;
			bool inventoryChanged = false;
			List<ItemDrop.ItemData> items = inventory.GetAllItems();
			for (int i = 0; i < items.Count; i++)
			{
				ItemDrop.ItemData item = items[i];
				if (item == null || item.m_customData == null)
					continue;
				bool wasPinned = item.m_customData.TryGetValue(state.LegacyPinKey, out string legacyValue) && legacyValue == "1";
				if (item.m_customData.TryGetValue(ItemIdKey, out string id))
					wasPinned |= state.LegacyItemIds.Remove(id);
				if (wasPinned && PlayerInventorySort.CanPinSlot(inventory, item.m_gridPos.x, item.m_gridPos.y))
					state.PinnedSlots.Add(SlotKey(item.m_gridPos.x, item.m_gridPos.y));
				if (item.m_customData.Remove(ItemIdKey))
					changed = inventoryChanged = true;
				if (item.m_customData.Remove(state.LegacyPinKey))
					changed = inventoryChanged = true;
			}

			// Chest item pins are intentionally discarded; pins now reserve player slots only.
			if (state.LegacyItemIds.Count > 0)
			{
				state.LegacyItemIds.Clear();
				changed = true;
			}
			state.LegacyMigrationComplete = true;
			if (inventoryChanged)
				GameAccess.Call(inventory, "Changed", true, false);
			if (changed)
				SaveState(state);
		}

		internal static void ClearLegacyItemPinData(Inventory inventory)
		{
			if (inventory == null)
				return;
			PinState state = GetActiveState();
			if (state == null)
				return;
			bool changed = false;
			List<ItemDrop.ItemData> items = inventory.GetAllItems();
			for (int i = 0; i < items.Count; i++)
			{
				ItemDrop.ItemData item = items[i];
				if (item == null || item.m_customData == null)
					continue;
				changed |= item.m_customData.Remove(ItemIdKey);
				changed |= item.m_customData.Remove(state.LegacyPinKey);
			}
			if (changed)
				GameAccess.Call(inventory, "Changed", true, false);
		}

		private static void SaveState(PinState state)
		{
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(state.FilePath));
				List<string> lines = new List<string>(state.PinnedSlots.Count);
				foreach (long key in state.PinnedSlots)
				{
					int x = (int)(uint)key;
					int y = (int)(key >> 32);
					lines.Add("player|" + x + "|" + y);
				}
				lines.Sort(StringComparer.Ordinal);
				File.WriteAllLines(state.FilePath, lines.ToArray());
			}
			catch (Exception ex)
			{
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not save character pin data: " + ex.Message);
			}
		}

		private static bool IsPlayerInventory(Inventory inventory)
		{
			Player player = Player.m_localPlayer;
			return inventory != null && (Object)(object)player != (Object)null &&
				ReferenceEquals(inventory, player.GetInventory());
		}

		private static long SlotKey(int x, int y)
		{
			return ((long)y << 32) | (uint)x;
		}

		private sealed class PinState
		{
			internal readonly string CharacterName;
			internal readonly string LegacyPinKey;
			internal readonly string FilePath;
			internal readonly HashSet<long> PinnedSlots;
			internal readonly HashSet<string> LegacyItemIds;
			internal bool LegacyMigrationComplete;

			internal PinState(string characterName, string legacyPinKey, string filePath,
				HashSet<long> pinnedSlots, HashSet<string> legacyItemIds)
			{
				CharacterName = characterName;
				LegacyPinKey = legacyPinKey;
				FilePath = filePath;
				PinnedSlots = pinnedSlots;
				LegacyItemIds = legacyItemIds;
			}
		}
	}

	public static class SonicChestFiltersApi
	{
		public static bool IsItemPinned(ItemDrop.ItemData item) => InventoryPins.IsPinned(item);

		public static bool IsFilterFieldFocused() =>
			ChestPanelUi.FilterFieldFocused || PlayerInventoryPanelUi.FilterFieldFocused;
	}

	internal static class InventoryPinUi
	{
		private const string PinControlName = "SonicChestFilters_PinControl";
		private static readonly Sprite[] PinSprites = new Sprite[2];

		internal static void Apply(InventoryGrid grid, Inventory inventory)
		{
			if ((Object)(object)grid == (Object)null || inventory == null)
				return;

			List<InventoryElement> elements = GameAccess.Get<List<InventoryElement>>(grid, "m_elements");
			if (elements == null)
				return;
			bool isPlayerInventory = (Object)(object)Player.m_localPlayer != (Object)null &&
				ReferenceEquals(inventory, Player.m_localPlayer.GetInventory());
			if (SonicChestFiltersPlugin.PinningEnabled && (Object)(object)Player.m_localPlayer != (Object)null)
				InventoryPins.MigrateLegacyPlayerPins(Player.m_localPlayer.GetInventory());
			if (SonicChestFiltersPlugin.PinningEnabled && !isPlayerInventory)
				InventoryPins.ClearLegacyItemPinData(inventory);
			if (!SonicChestFiltersPlugin.PinningEnabled || !isPlayerInventory)
			{
				for (int i = 0; i < elements.Count; i++)
				{
					InventoryElement element = elements[i];
					if ((Object)(object)element == (Object)null || (Object)(object)element.m_button == (Object)null)
						continue;
					Transform stale = element.m_button.transform.Find(PinControlName);
					if ((Object)(object)stale != (Object)null)
						Object.Destroy(stale.gameObject);
				}
				return;
			}

			for (int i = 0; i < elements.Count; i++)
			{
				InventoryElement element = elements[i];
				if ((Object)(object)element == (Object)null || (Object)(object)element.m_button == (Object)null)
					continue;

				ItemDrop.ItemData item = inventory.GetItemAt(element.Position.x, element.Position.y);
				bool eligible = PlayerInventorySort.CanPinSlot(inventory, element.Position.x, element.Position.y);
				Transform existing = element.m_button.transform.Find(PinControlName);
				if (!eligible)
				{
					if ((Object)(object)existing != (Object)null)
						Object.Destroy(existing.gameObject);
					continue;
				}

				PinControlClickHandler handler = null;
				Image icon = null;
				if ((Object)(object)existing != (Object)null)
				{
					handler = existing.GetComponent<PinControlClickHandler>();
					icon = existing.GetComponent<Image>();
					if ((Object)(object)handler == (Object)null || (Object)(object)icon == (Object)null)
					{
						Object.Destroy(existing.gameObject);
						existing = null;
					}
				}
				if ((Object)(object)existing == (Object)null)
					CreateControl(element.m_button.transform, out handler, out icon);
				if ((Object)(object)handler == (Object)null || (Object)(object)icon == (Object)null)
					continue;

				handler.Bind(inventory, element.Position.x, element.Position.y, item, icon);
			}
		}

		private static void CreateControl(Transform parent, out PinControlClickHandler handler, out Image icon)
		{
			GameObject control = new GameObject(PinControlName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(PinControlClickHandler));
			control.transform.SetParent(parent, false);
			RectTransform rect = control.GetComponent<RectTransform>();
			rect.anchorMin = new Vector2(0f, 1f);
			rect.anchorMax = new Vector2(0f, 1f);
			rect.pivot = new Vector2(0f, 1f);
			rect.anchoredPosition = new Vector2(1f, -1f);
			rect.sizeDelta = new Vector2(18f, 18f);
			icon = control.GetComponent<Image>();
			icon.sprite = GetPinSprite(false);
			icon.preserveAspect = true;
			icon.raycastTarget = true;
			handler = control.GetComponent<PinControlClickHandler>();
		}

		internal static Sprite GetPinSprite(bool pinned)
		{
			int index = pinned ? 1 : 0;
			if ((Object)(object)PinSprites[index] != (Object)null)
				return PinSprites[index];

			string resourceName = pinned ? "SonicChestFilters.assets.pushpin.rgba" : "SonicChestFilters.assets.pushpin-muted.rgba";
			using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
			{
				if (stream == null)
					throw new InvalidOperationException("Embedded pushpin image is missing.");
				using (MemoryStream buffer = new MemoryStream())
				{
					stream.CopyTo(buffer);
					Texture2D texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
					texture.LoadRawTextureData(buffer.ToArray());
					texture.Apply(false, true);
					texture.name = pinned ? "SonicChestFilters_PushpinActive" : "SonicChestFilters_PushpinInactive";
					texture.filterMode = FilterMode.Bilinear;
					PinSprites[index] = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 64f);
					PinSprites[index].name = texture.name;
				}
			}
			return PinSprites[index];
		}
	}
	internal sealed class PinControlClickHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
		IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
	{
		private Inventory _inventory;
		private Image _icon;
		private int _x;
		private int _y;
		private bool _hasItem;
		private bool _pinned;
		private bool _hovered;

		internal void Bind(Inventory inventory, int x, int y, ItemDrop.ItemData item, Image icon)
		{
			_inventory = inventory;
			_icon = icon;
			_x = x;
			_y = y;
			_hasItem = item != null;
			_pinned = InventoryPins.IsSlotPinned(inventory, x, y);
			RefreshVisual();
		}

		private void RefreshVisual()
		{
			if ((Object)(object)_icon == (Object)null)
				return;
			_icon.sprite = InventoryPinUi.GetPinSprite(_pinned);
			_icon.preserveAspect = true;
			float alpha = _pinned || _hasItem ? 1f : (_hovered ? 0.72f : 0f);
			_icon.color = new Color(1f, 1f, 1f, alpha);
		}

		public void OnPointerEnter(PointerEventData eventData)
		{
			_hovered = true;
			RefreshVisual();
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			_hovered = false;
			RefreshVisual();
		}

		public void OnPointerDown(PointerEventData eventData)
		{
			if (eventData.button != PointerEventData.InputButton.Left)
				Forward(eventData, ExecuteEvents.pointerDownHandler);
		}

		public void OnPointerUp(PointerEventData eventData)
		{
			if (eventData.button != PointerEventData.InputButton.Left)
				Forward(eventData, ExecuteEvents.pointerUpHandler);
		}

		public void OnPointerClick(PointerEventData eventData)
		{
			if (eventData.button == PointerEventData.InputButton.Left)
			{
				_pinned = InventoryPins.ToggleSlot(_inventory, _x, _y);
				RefreshVisual();
				return;
			}
			Forward(eventData, ExecuteEvents.pointerClickHandler);
		}

		private void Forward<T>(PointerEventData eventData, ExecuteEvents.EventFunction<T> handler)
			where T : IEventSystemHandler
		{
			Transform parent = transform.parent;
			if ((Object)(object)parent != (Object)null)
				ExecuteEvents.ExecuteHierarchy(parent.gameObject, eventData, handler);
		}
	}
}
