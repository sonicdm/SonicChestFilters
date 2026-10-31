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
			if (!SonicChestFiltersPlugin.PinningEnabled)
				return false;
			if (item == null || item.m_customData == null)
				return false;
			PinState state = GetActiveState();
			if (state == null)
				return false;
			MigrateLegacyPin(item, state);
			return item.m_customData.TryGetValue(ItemIdKey, out string id) && state.PinnedIds.Contains(id);
		}

		internal static bool Toggle(ItemDrop.ItemData item)
		{
			if (!SonicChestFiltersPlugin.PinningEnabled)
				return false;
			if (item == null || item.m_customData == null)
				return false;
			PinState state = GetActiveState();
			if (state == null)
				return false;
			MigrateLegacyPin(item, state);
			string id;
			if (!item.m_customData.TryGetValue(ItemIdKey, out id))
			{
				id = Guid.NewGuid().ToString("N");
				item.m_customData[ItemIdKey] = id;
			}
			if (state.PinnedIds.Remove(id))
			{
				SaveState(state);
				RemoveItemIdIfUnused(item, id);
				return false;
			}
			state.PinnedIds.Add(id);
			SaveState(state);
			return true;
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
			HashSet<string> pinnedIds = new HashSet<string>(StringComparer.Ordinal);
			try
			{
				if (File.Exists(filePath))
					foreach (string line in File.ReadAllLines(filePath))
						if (!string.IsNullOrWhiteSpace(line))
							pinnedIds.Add(line.Trim());
			}
			catch (Exception ex)
			{
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not load character pin data: " + ex.Message);
			}
			_activeState = new PinState(characterName, LegacyPinKeyPrefix + characterName, filePath, pinnedIds);
			return _activeState;
		}

		private static void MigrateLegacyPin(ItemDrop.ItemData item, PinState state)
		{
			if (!item.m_customData.TryGetValue(state.LegacyPinKey, out string value) || value != "1")
				return;
			if (!item.m_customData.TryGetValue(ItemIdKey, out string id))
			{
				id = Guid.NewGuid().ToString("N");
				item.m_customData[ItemIdKey] = id;
			}
			state.PinnedIds.Add(id);
			item.m_customData.Remove(state.LegacyPinKey);
			SaveState(state);
		}

		private static void SaveState(PinState state)
		{
			try
			{
				Directory.CreateDirectory(Path.GetDirectoryName(state.FilePath));
				List<string> lines = new List<string>(state.PinnedIds);
				lines.Sort(StringComparer.Ordinal);
				File.WriteAllLines(state.FilePath, lines.ToArray());
			}
			catch (Exception ex)
			{
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not save character pin data: " + ex.Message);
			}
		}

		private static void RemoveItemIdIfUnused(ItemDrop.ItemData item, string id)
		{
			try
			{
				string directory = Path.Combine(SonicChestFiltersPlugin.PinDataDirectory, "Pins");
				if (Directory.Exists(directory))
				{
					string[] files = Directory.GetFiles(directory, "*.pins");
					for (int i = 0; i < files.Length; i++)
						if (Array.IndexOf(File.ReadAllLines(files[i]), id) >= 0)
							return;
				}
				item.m_customData.Remove(ItemIdKey);
			}
			catch (Exception ex)
			{
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not clean up item pin metadata: " + ex.Message);
			}
		}

		private sealed class PinState
		{
			internal readonly string CharacterName;
			internal readonly string LegacyPinKey;
			internal readonly string FilePath;
			internal readonly HashSet<string> PinnedIds;

			internal PinState(string characterName, string legacyPinKey, string filePath, HashSet<string> pinnedIds)
			{
				CharacterName = characterName;
				LegacyPinKey = legacyPinKey;
				FilePath = filePath;
				PinnedIds = pinnedIds;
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
			if (!SonicChestFiltersPlugin.PinningEnabled)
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

			bool isPlayerInventory = (Object)(object)Player.m_localPlayer != (Object)null &&
				inventory == Player.m_localPlayer.GetInventory();
			for (int i = 0; i < elements.Count; i++)
			{
				InventoryElement element = elements[i];
				if ((Object)(object)element == (Object)null || (Object)(object)element.m_button == (Object)null)
					continue;

				ItemDrop.ItemData item = inventory.GetItemAt(element.Position.x, element.Position.y);
				bool eligible = item != null && (!isPlayerInventory || PlayerInventorySort.CanPinItem(inventory, item));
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

			handler.Bind(item, icon);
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
	internal sealed class PinControlClickHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
	{
		private ItemDrop.ItemData _item;
		private Image _icon;

		internal void Bind(ItemDrop.ItemData item, Image icon)
		{
			_item = item;
			_icon = icon;
			bool pinned = InventoryPins.IsPinned(item);
			_icon.sprite = InventoryPinUi.GetPinSprite(pinned);
			_icon.preserveAspect = true;
			_icon.color = Color.white;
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
				_icon.sprite = InventoryPinUi.GetPinSprite(InventoryPins.Toggle(_item));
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
