using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace SonicChestFilters
{
	internal enum SortField
	{
		Category,
		Name,
		Subtype,
		Quality,
		Weight,
		Value,
		StackSize,
		MaxStackSize,
		FoodHealth,
		FoodStamina,
		FoodEitr,
		FoodDuration,
		FoodRegeneration,
		Armor,
		FoodFirst,
		FoodFocus,
		None
	}

	internal struct SortProfile
	{
		internal SortField Primary;
		internal SortField Secondary;
		internal SortField Tertiary;
		internal bool Descending;
		internal bool MergeStacks;
	}

	internal static class SortOptions
	{
		private static readonly SortField[] SelectableFields =
		{
			SortField.Category,
			SortField.Name,
			SortField.Subtype,
			SortField.Quality,
			SortField.Weight,
			SortField.StackSize,
			SortField.MaxStackSize,
			SortField.FoodHealth,
			SortField.FoodStamina,
			SortField.FoodEitr,
			SortField.FoodDuration,
			SortField.FoodRegeneration,
			SortField.Armor,
			SortField.FoodFirst,
			SortField.FoodFocus,
			SortField.None
		};
		private static ConfigEntry<int> _chestPrimary;
		private static ConfigEntry<int> _chestSecondary;
		private static ConfigEntry<int> _chestTertiary;
		private static ConfigEntry<bool> _chestDescending;
		private static ConfigEntry<bool> _legacyChestMergeStacks;
		private static ConfigEntry<bool> _mergeStacks;
		private static ConfigEntry<int> _playerPrimary;
		private static ConfigEntry<int> _playerSecondary;
		private static ConfigEntry<int> _playerTertiary;
		private static ConfigEntry<bool> _playerDescending;

		internal static void Initialize(ConfigFile config)
		{
			_chestPrimary = config.Bind("Chest Sorting", "Primary", (int)SortField.Category, "Primary chest sort field.");
			_chestSecondary = config.Bind("Chest Sorting", "Secondary", (int)SortField.Name, "Secondary chest sort field.");
			_chestTertiary = config.Bind("Chest Sorting", "Tertiary", (int)SortField.None, "Optional third chest sort field.");
			_chestDescending = config.Bind("Chest Sorting", "Descending", false, "Sort chest items in descending order.");
			_legacyChestMergeStacks = config.Bind("Chest Sorting", "MergeStacks", true, "Legacy setting; use Sorting.MergeStacks instead.");
			_mergeStacks = config.Bind("Sorting", "MergeStacks", _legacyChestMergeStacks.Value, "Merge compatible stacks when sorting player inventory or chests.");
			config.Remove(new ConfigDefinition("Chest Sorting", "MergeStacks"));
			config.Save();
			_playerPrimary = config.Bind("Player Sorting", "Primary", (int)SortField.Category, "Primary player inventory sort field.");
			_playerSecondary = config.Bind("Player Sorting", "Secondary", (int)SortField.Name, "Secondary player inventory sort field.");
			_playerTertiary = config.Bind("Player Sorting", "Tertiary", (int)SortField.None, "Optional third player sort field.");
			_playerDescending = config.Bind("Player Sorting", "Descending", false, "Sort player items in descending order.");
		}

		internal static SortProfile GetChestProfile(Container chest)
		{
			SortProfile defaults = GetDefaultChestProfile();
			string chestId = ChestSortProfileStore.GetChestId(chest);
			SortProfile profile = ChestSortProfileStore.TryGet(chestId, out SortProfile saved) ? saved : defaults;
			profile.MergeStacks = MergeStacksEnabled;
			return profile;
		}

		private static SortProfile GetDefaultChestProfile()
		{
			return new SortProfile
			{
				Primary = ReadField(_chestPrimary, SortField.Category),
				Secondary = ReadField(_chestSecondary, SortField.Name),
				Tertiary = ReadField(_chestTertiary, SortField.None),
				Descending = _chestDescending != null && _chestDescending.Value,
				MergeStacks = MergeStacksEnabled
			};
		}

		internal static SortProfile GetPlayerProfile()
		{
			return new SortProfile
			{
				Primary = ReadField(_playerPrimary, SortField.Category),
				Secondary = ReadField(_playerSecondary, SortField.Name),
				Tertiary = ReadField(_playerTertiary, SortField.None),
				Descending = _playerDescending != null && _playerDescending.Value,
				MergeStacks = MergeStacksEnabled
			};
		}

		internal static void ToggleChestDescending(Container chest)
		{
			SortProfile profile = GetChestProfile(chest);
			profile.Descending = !profile.Descending;
			SaveChestProfile(chest, profile);
		}

		internal static bool MergeStacksEnabled => _mergeStacks == null || _mergeStacks.Value;
		internal static void SetMergeStacksEnabled(bool value) { if (_mergeStacks != null) _mergeStacks.Value = value; }
		internal static void TogglePlayerDescending() => Toggle(_playerDescending);
		internal static List<string> GetFieldLabels()
		{
			List<string> labels = new List<string>(SelectableFields.Length);
			for (int i = 0; i < SelectableFields.Length; i++)
				labels.Add(FieldLabel(SelectableFields[i]));
			return labels;
		}

		internal static int GetFieldOptionIndex(SortField field)
		{
			int index = Array.IndexOf(SelectableFields, field);
			return index >= 0 ? index : Array.IndexOf(SelectableFields, SortField.Name);
		}

		internal static bool IsSelectableField(SortField field) => Array.IndexOf(SelectableFields, field) >= 0;

		internal static void SetChestPrimary(Container chest, int value) => SetChestField(chest, value, 0);
		internal static void SetChestSecondary(Container chest, int value) => SetChestField(chest, value, 1);
		internal static void SetChestTertiary(Container chest, int value) => SetChestField(chest, value, 2);
		internal static void SetPlayerPrimary(int value) => SetFieldFromOption(_playerPrimary, value);
		internal static void SetPlayerSecondary(int value) => SetFieldFromOption(_playerSecondary, value);
		internal static void SetPlayerTertiary(int value) => SetFieldFromOption(_playerTertiary, value);

		internal static void ResetChest(Container chest)
		{
			ChestSortProfileStore.Remove(ChestSortProfileStore.GetChestId(chest));
		}

		private static void SetChestField(Container chest, int optionIndex, int target)
		{
			if (optionIndex < 0 || optionIndex >= SelectableFields.Length)
				return;
			SortProfile profile = GetChestProfile(chest);
			SortField selected = SelectableFields[optionIndex];
			if (target == 0) profile.Primary = selected;
			else if (target == 1) profile.Secondary = selected;
			else profile.Tertiary = selected;
			SaveChestProfile(chest, profile);
		}

		private static void SaveChestProfile(Container chest, SortProfile profile)
		{
			ChestSortProfileStore.Set(ChestSortProfileStore.GetChestId(chest, create: true), profile, GetDefaultChestProfile());
		}

		internal static void ResetPlayer()
		{
			SetField(_playerPrimary, SortField.Category);
			SetField(_playerSecondary, SortField.Name);
			SetField(_playerTertiary, SortField.None);
			if (_playerDescending != null) _playerDescending.Value = false;
		}

		internal static string FieldLabel(SortField field)
		{
			switch (field)
			{
				case SortField.Category: return "Category";
				case SortField.Name: return "Name";
				case SortField.Subtype: return "Subtype / skill";
				case SortField.Quality: return "Quality";
				case SortField.Weight: return "Unit weight";
				case SortField.Value: return "Value";
				case SortField.StackSize: return "Stack count";
				case SortField.MaxStackSize: return "Max stack";
				case SortField.FoodHealth: return "Food health";
				case SortField.FoodStamina: return "Food stamina";
				case SortField.FoodEitr: return "Food eitr";
				case SortField.FoodDuration: return "Food duration";
				case SortField.FoodRegeneration: return "Food regen";
				case SortField.Armor: return "Armor";
				case SortField.FoodFirst: return "Food first";
				case SortField.FoodFocus: return "Food focus";
				case SortField.None: return "None";
				default: return "Category";
			}
		}

		internal static string Describe(SortProfile profile)
		{
			return FieldLabel(profile.Primary) + " > " + FieldLabel(profile.Secondary)
				+ (profile.Tertiary == SortField.None ? string.Empty : " > " + FieldLabel(profile.Tertiary))
				+ (profile.Descending ? " (descending)" : " (ascending)");
		}

		internal static int Compare(ItemDrop.ItemData a, ItemDrop.ItemData b, SortProfile profile)
		{
			int result = CompareField(a, b, profile.Primary);
			if (profile.Primary != SortField.None && result != 0)
				return profile.Descending ? -result : result;

			if (profile.Secondary != profile.Primary)
			{
				result = CompareField(a, b, profile.Secondary);
				if (result != 0)
					return profile.Descending ? -result : result;
			}
			if (profile.Tertiary != SortField.None && profile.Tertiary != profile.Primary && profile.Tertiary != profile.Secondary)
			{
				result = CompareField(a, b, profile.Tertiary);
				if (result != 0)
					return profile.Descending ? -result : result;
			}
			if (result == 0)
				result = CompareField(a, b, SortField.Category);
			if (result == 0)
				result = CompareField(a, b, SortField.Name);
			if (result == 0 && a.m_shared != null && b.m_shared != null)
				result = b.m_quality.CompareTo(a.m_quality);
			if (result == 0 && a.m_shared != null && b.m_shared != null)
				result = string.Compare(a.m_shared.m_name, b.m_shared.m_name, StringComparison.OrdinalIgnoreCase);
			if (result == 0)
				result = a.m_variant.CompareTo(b.m_variant);
			if (result == 0)
				result = a.m_worldLevel.CompareTo(b.m_worldLevel);
			if (result == 0)
			{
				int row = a.m_gridPos.y.CompareTo(b.m_gridPos.y);
				result = row != 0 ? row : a.m_gridPos.x.CompareTo(b.m_gridPos.x);
			}
			return result;
		}

		private static int CompareField(ItemDrop.ItemData a, ItemDrop.ItemData b, SortField field)
		{
			if (a == null || b == null)
				return a == b ? 0 : (a == null ? -1 : 1);
			if (a.m_shared == null || b.m_shared == null)
				return a.m_shared == b.m_shared ? 0 : (a.m_shared == null ? -1 : 1);

			switch (field)
			{
				case SortField.Category:
					return ((int)a.m_shared.m_itemType).CompareTo((int)b.m_shared.m_itemType);
				case SortField.Name:
					return string.Compare(ItemMatch.GetLocalizedName(a.m_shared.m_name), ItemMatch.GetLocalizedName(b.m_shared.m_name), StringComparison.OrdinalIgnoreCase);
				case SortField.Subtype:
					int skill = ((int)a.m_shared.m_skillType).CompareTo((int)b.m_shared.m_skillType);
					return skill != 0 ? skill : string.Compare(a.m_shared.m_ammoType, b.m_shared.m_ammoType, StringComparison.OrdinalIgnoreCase);
				case SortField.Quality: return a.m_quality.CompareTo(b.m_quality);
				case SortField.Weight: return GetWeight(a).CompareTo(GetWeight(b));
				case SortField.Value: return a.m_shared.m_value.CompareTo(b.m_shared.m_value);
				case SortField.StackSize: return a.m_stack.CompareTo(b.m_stack);
				case SortField.MaxStackSize: return a.m_shared.m_maxStackSize.CompareTo(b.m_shared.m_maxStackSize);
				case SortField.FoodHealth: return a.m_shared.m_food.CompareTo(b.m_shared.m_food);
				case SortField.FoodStamina: return a.m_shared.m_foodStamina.CompareTo(b.m_shared.m_foodStamina);
				case SortField.FoodEitr: return a.m_shared.m_foodEitr.CompareTo(b.m_shared.m_foodEitr);
				case SortField.FoodDuration: return a.m_shared.m_foodBurnTime.CompareTo(b.m_shared.m_foodBurnTime);
				case SortField.FoodRegeneration: return a.m_shared.m_foodRegen.CompareTo(b.m_shared.m_foodRegen);
				case SortField.Armor: return (a.m_shared.m_armor + a.m_shared.m_armorPerLevel * (a.m_quality - 1)).CompareTo(b.m_shared.m_armor + b.m_shared.m_armorPerLevel * (b.m_quality - 1));
				case SortField.FoodFirst: return IsFood(b).CompareTo(IsFood(a));
				case SortField.FoodFocus: return GetFoodFocus(a).CompareTo(GetFoodFocus(b));
				case SortField.None: return 0;
				default: return 0;
			}
		}

		private static float GetWeight(ItemDrop.ItemData item)
		{
			return item.m_shared.m_weight * (1f + item.m_shared.m_scaleWeightByQuality * (item.m_quality - 1));
		}

		private static bool IsFood(ItemDrop.ItemData item)
		{
			return item != null && item.m_shared != null &&
				(item.m_shared.m_food > 0f || item.m_shared.m_foodStamina > 0f || item.m_shared.m_foodEitr > 0f);
		}

		// These are derived groups: Valheim stores food stats, not food subtypes.
		// Non-foods sort after foods when this field is selected in ascending order.
		private static int GetFoodFocus(ItemDrop.ItemData item)
		{
			if (!IsFood(item))
				return int.MaxValue;
			float health = item.m_shared.m_food;
			float stamina = item.m_shared.m_foodStamina;
			float eitr = item.m_shared.m_foodEitr;
			float maximum = Mathf.Max(health, Mathf.Max(stamina, eitr));
			int tied = (Mathf.Approximately(health, maximum) ? 1 : 0) +
				(Mathf.Approximately(stamina, maximum) ? 1 : 0) +
				(Mathf.Approximately(eitr, maximum) ? 1 : 0);
			if (tied > 1)
				return 3;
			if (Mathf.Approximately(health, maximum)) return 0;
			if (Mathf.Approximately(stamina, maximum)) return 1;
			return 2;
		}

		private static SortField ReadField(ConfigEntry<int> entry, SortField fallback)
		{
			if (entry == null)
				return fallback;
			SortField field = (SortField)entry.Value;
			return Array.IndexOf(SelectableFields, field) >= 0 ? field : fallback;
		}

		private static void SetFieldFromOption(ConfigEntry<int> entry, int optionIndex)
		{
			if (entry != null && optionIndex >= 0 && optionIndex < SelectableFields.Length)
				entry.Value = (int)SelectableFields[optionIndex];
		}

		private static void SetField(ConfigEntry<int> entry, SortField field)
		{
			if (entry != null && Array.IndexOf(SelectableFields, field) >= 0)
				entry.Value = (int)field;
		}

		private static void Toggle(ConfigEntry<bool> entry)
		{
			if (entry != null)
				entry.Value = !entry.Value;
		}
	}
}
