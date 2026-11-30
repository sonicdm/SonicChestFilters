using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SonicChestFilters
{
	internal static class ChestSortProfileStore
	{
		private const string ChestIdKey = "com.sonicdm.valheim.sonicchestfilters.sort_id";
		private static readonly Dictionary<string, SortProfile> Profiles = new Dictionary<string, SortProfile>(StringComparer.Ordinal);
		private static string _loadedWorldId;
		private static bool _hasLoadedWorld;
		private static bool _warnedMissingWorld;
		private static bool _warnedMissingChest;

		internal static bool TryGet(string chestId, out SortProfile profile)
		{
			profile = default(SortProfile);
			if (string.IsNullOrEmpty(chestId) || !EnsureLoaded())
				return false;
			return Profiles.TryGetValue(chestId, out profile);
		}

		internal static bool Set(string chestId, SortProfile profile, SortProfile defaults)
		{
			if (string.IsNullOrEmpty(chestId) || !EnsureLoaded())
				return false;

			if (SameProfile(profile, defaults))
			{
				if (!Profiles.Remove(chestId))
					return true;
			}
			else
				Profiles[chestId] = profile;
			return Save();
		}

		internal static bool Remove(string chestId)
		{
			if (string.IsNullOrEmpty(chestId) || !EnsureLoaded())
				return false;
			bool removed = Profiles.Remove(chestId);
			return !removed || Save();
		}

		/// <summary>
		/// Returns the chest's persistent sort ID, stored in its own ZDO. ZDOIDs cannot be used:
		/// Valheim renumbers every ZDO in load order each time the world loads, so a ZDOID saved
		/// in one session points at nothing (or another chest) in the next. With
		/// <paramref name="create"/>, a new ID is assigned when the local player owns the chest.
		/// </summary>
		internal static string GetChestId(Container chest, bool create = false)
		{
			if ((Object)(object)chest == (Object)null)
				return null;

			ZNetView view = GameAccess.Get<ZNetView>(chest, "m_nview");
			ZDO zdo = (Object)(object)view != (Object)null && view.IsValid() ? view.GetZDO() : null;
			if (zdo != null)
			{
				string id = zdo.GetString(ChestIdKey, string.Empty);
				if (!string.IsNullOrEmpty(id) || !create)
					return string.IsNullOrEmpty(id) ? null : id;
				if (view.IsOwner())
				{
					id = Guid.NewGuid().ToString("N");
					zdo.Set(ChestIdKey, id);
					return id;
				}
			}
			else if (!create)
				return null;

			if (!_warnedMissingChest)
			{
				_warnedMissingChest = true;
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Cannot persist chest sort options because the open container has no valid, locally owned ZDO.");
			}
			return null;
		}

		private static bool EnsureLoaded()
		{
			if (!TryGetWorldId(out string worldId))
			{
				if (!_warnedMissingWorld)
				{
					_warnedMissingWorld = true;
					SonicChestFiltersPlugin.ModLogger?.LogWarning("Cannot persist chest sort options because the active world ID is unavailable.");
				}
				return false;
			}

			if (_hasLoadedWorld && string.Equals(_loadedWorldId, worldId, StringComparison.Ordinal))
				return true;

			_loadedWorldId = worldId;
			_hasLoadedWorld = true;
			Profiles.Clear();
			string path = GetPath(worldId);
			if (!File.Exists(path))
				return true;

			try
			{
				string[] lines = File.ReadAllLines(path);
				for (int i = 0; i < lines.Length; i++)
				{
					string[] parts = lines[i].Split('|');
					// Legacy entries keyed by ZDOID ("user:id") were never stable across loads; drop them.
					if (parts.Length != 6 || string.IsNullOrEmpty(parts[0]) || parts[0].IndexOf(':') >= 0)
						continue;
					if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int primary) ||
						!int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int secondary) ||
						!int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int tertiary) ||
						!bool.TryParse(parts[4], out bool descending) ||
						!bool.TryParse(parts[5], out bool mergeStacks) ||
						!SortOptions.IsSelectableField((SortField)primary) ||
						!SortOptions.IsSelectableField((SortField)secondary) ||
						!SortOptions.IsSelectableField((SortField)tertiary))
						continue;

					Profiles[parts[0]] = new SortProfile
					{
						Primary = (SortField)primary,
						Secondary = (SortField)secondary,
						Tertiary = (SortField)tertiary,
						Descending = descending,
						MergeStacks = mergeStacks
					};
				}
			}
			catch (Exception ex)
			{
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not load world chest sort options: " + ex.Message);
			}
			return true;
		}

		private static bool Save()
		{
			try
			{
				string path = GetPath(_loadedWorldId);
				string directory = Path.GetDirectoryName(path);
				Directory.CreateDirectory(directory);
				if (Profiles.Count == 0)
				{
					if (File.Exists(path))
						File.Delete(path);
					return true;
				}
				List<string> lines = new List<string>(Profiles.Count);
				foreach (KeyValuePair<string, SortProfile> entry in Profiles)
				{
					SortProfile profile = entry.Value;
					lines.Add(string.Join("|", entry.Key,
						((int)profile.Primary).ToString(CultureInfo.InvariantCulture),
						((int)profile.Secondary).ToString(CultureInfo.InvariantCulture),
						((int)profile.Tertiary).ToString(CultureInfo.InvariantCulture),
						profile.Descending.ToString(), profile.MergeStacks.ToString()));
				}
				lines.Sort(StringComparer.Ordinal);

				string temporaryPath = path + ".tmp";
				File.WriteAllLines(temporaryPath, lines);
				if (File.Exists(path))
					File.Replace(temporaryPath, path, null);
				else
					File.Move(temporaryPath, path);
				return true;
			}
			catch (Exception ex)
			{
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not save world chest sort options: " + ex.Message);
				return false;
			}
		}

		private static string GetPath(string worldId)
		{
			string directory = SonicChestFiltersPlugin.PinDataDirectory;
			if (string.IsNullOrEmpty(directory))
				directory = Path.Combine(BepInEx.Paths.ConfigPath, "SonicChestFilters");
			return Path.Combine(directory, "ChestSortProfiles_" + worldId + ".txt");
		}

		private static bool TryGetWorldId(out string worldId)
		{
			worldId = null;
			try
			{
				Type znetType = AccessTools.TypeByName("ZNet");
				if (znetType == null)
					return false;

				const BindingFlags staticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
				PropertyInfo instanceProperty = znetType.GetProperty("instance", staticFlags);
				object instance = instanceProperty == null ? null : instanceProperty.GetValue(null, null);
				if (instance == null)
				{
					FieldInfo instanceField = znetType.GetField("instance", staticFlags);
					instance = instanceField == null ? null : instanceField.GetValue(null);
				}
				if (instance == null)
					return false;

				MethodInfo worldIdMethod = AccessTools.Method(znetType, "GetWorldUID");
				object id = worldIdMethod == null ? null : worldIdMethod.Invoke(instance, null);
				if (id != null)
				{
					worldId = Convert.ToString(id, CultureInfo.InvariantCulture);
					if (!string.IsNullOrEmpty(worldId))
						return true;
				}

				FieldInfo worldField = znetType.GetField("m_world", staticFlags | BindingFlags.Instance);
				object world = worldField == null ? null : worldField.GetValue(worldField.IsStatic ? null : instance);
				FieldInfo uidField = world == null ? null : world.GetType().GetField("m_uid", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
				object uid = uidField == null ? null : uidField.GetValue(world);
				if (uid == null)
					return false;
				worldId = Convert.ToString(uid, CultureInfo.InvariantCulture);
				return !string.IsNullOrEmpty(worldId);
			}
			catch (Exception ex)
			{
				SonicChestFiltersPlugin.ModLogger?.LogWarning("Could not read active world ID for chest sort options: " + ex.Message);
				return false;
			}
		}

		private static bool SameProfile(SortProfile a, SortProfile b)
		{
			return a.Primary == b.Primary && a.Secondary == b.Secondary && a.Tertiary == b.Tertiary &&
				a.Descending == b.Descending && a.MergeStacks == b.MergeStacks;
		}
	}
}
