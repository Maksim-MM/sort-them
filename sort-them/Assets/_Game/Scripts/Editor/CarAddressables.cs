using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace SortThem.Editor
{
    public static class CarAddressables
    {
        public const string GroupName = "Cars";
        const string SetPath = Paths.Data + "/CarPrefabSet.asset";

        public static AssetReferenceGameObject Reference(GameObject prefab)
        {
            if (prefab == null) return null;
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(prefab));
            if (string.IsNullOrEmpty(guid)) return null;
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings != null)
            {
                var entry = settings.CreateOrMoveEntry(guid, EnsureGroup(settings), false, false);
                entry.address = prefab.name;
            }
            return new AssetReferenceGameObject(guid);
        }

        [MenuItem("SortThem/Cars: Setup Addressables")]
        public static void EnsureAll()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("CarAddressables: останови Play."); return; }
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            if (settings == null) { Debug.LogError("CarAddressables: нет AddressableAssetSettings."); return; }
            int count = 0, missing = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:CarItemData", new[] { Paths.Cars }))
            {
                var data = AssetDatabase.LoadAssetAtPath<CarItemData>(AssetDatabase.GUIDToAssetPath(guid));
                var prefab = data != null && data.Prefab != null ? data.Prefab.editorAsset as GameObject : null;
                if (prefab == null) { missing++; continue; }
                data.Prefab = Reference(prefab);
                EditorUtility.SetDirty(data);
                count++;
            }
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, null, true, true);
            EnsureSet();
            AssetDatabase.SaveAssets();
            Debug.Log($"CarAddressables: group {GroupName}, cars {count}, without prefab {missing}");
        }

        public static void EnsureSet()
        {
            var settings = AddressableAssetSettingsDefaultObject.Settings;
            var guids = new List<string>();
            var prefabs = new List<GameObject>();
            foreach (var path in AssetDatabase.FindAssets("t:CarItemData", new[] { Paths.Cars }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, System.StringComparer.Ordinal))
            {
                var data = AssetDatabase.LoadAssetAtPath<CarItemData>(path);
                var prefab = data != null && data.Prefab != null ? data.Prefab.editorAsset as GameObject : null;
                if (prefab == null) continue;
                guids.Add(data.Prefab.AssetGUID);
                prefabs.Add(prefab);
            }
            var set = AssetDatabase.LoadAssetAtPath<CarPrefabSet>(SetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CarPrefabSet>();
                AssetDatabase.CreateAsset(set, SetPath);
            }
            if (!set.Guids.SequenceEqual(guids) || !set.Prefabs.SequenceEqual(prefabs))
            {
                set.Guids = guids.ToArray();
                set.Prefabs = prefabs.ToArray();
                EditorUtility.SetDirty(set);
                AssetDatabase.SaveAssetIfDirty(set);
            }
            string guid = AssetDatabase.AssetPathToGUID(SetPath);
            var group = EnsureGroup(settings);
            var entry = settings.FindAssetEntry(guid);
            if (entry != null && entry.parentGroup == group && entry.address == CarPrefabSet.Address) return;
            settings.CreateOrMoveEntry(guid, group, false, false).address = CarPrefabSet.Address;
            settings.SetDirty(AddressableAssetSettings.ModificationEvent.EntryMoved, null, true, true);
            AssetDatabase.SaveAssetIfDirty(group);
        }

        static AddressableAssetGroup EnsureGroup(AddressableAssetSettings settings)
        {
            var group = settings.FindGroup(GroupName);
            if (group != null) return group;
            group = settings.CreateGroup(GroupName, false, false, true, null, typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var bundled = group.GetSchema<BundledAssetGroupSchema>();
            bundled.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kLocalBuildPath);
            bundled.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kLocalLoadPath);
            bundled.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackTogether;
            bundled.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZ4;
            return group;
        }
    }
}
