using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FrogGame.EditorTools
{
    /// <summary>Keeps every GameDatabase filled with all data assets, so new content appears in the game by itself.</summary>
    public class GameDatabaseSync : AssetPostprocessor
    {
        private static bool scheduled;

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (scheduled || !imported.Concat(deleted).Any(path => path.EndsWith(".asset"))) return;
            scheduled = true;
            EditorApplication.delayCall += () =>
            {
                scheduled = false;
                Sync();
            };
        }

        [MenuItem("Frog Game/Refresh Game Database")]
        public static void Sync()
        {
            foreach (GameDatabase database in LoadAll<GameDatabase>())
            {
                bool changed = Fill(database.frogs);
                changed |= Fill(database.bugs);
                changed |= Fill(database.rewards);
                changed |= Fill(database.upgrades);
                changed |= Fill(database.currencies);
                if (!changed) continue;
                EditorUtility.SetDirty(database);
                AssetDatabase.SaveAssetIfDirty(database);
            }
        }

        private static bool Fill<T>(List<T> list) where T : GameDataAsset
        {
            List<T> found = LoadAll<T>();
            // Known assets keep their place; new ones go last and give way if their ID is taken.
            List<T> result = list.Where(item => item != null && found.Contains(item)).Distinct().ToList();
            result.AddRange(found.Where(item => !result.Contains(item)));

            var ids = new HashSet<string>();
            foreach (T item in result)
                if (!ids.Add(item.Id)) ids.Add(GiveUniqueId(item, ids));

            if (result.SequenceEqual(list)) return false;
            list.Clear();
            list.AddRange(result);
            return true;
        }

        /// <summary>Duplicating an asset copies its ID, which would mix up the two in the save file.</summary>
        private static string GiveUniqueId(GameDataAsset asset, HashSet<string> taken)
        {
            string baseId = GameDataAsset.MakeId(asset.name), id = baseId;
            for (int i = 2; taken.Contains(id); i++) id = $"{baseId}_{i}";
            var serialized = new SerializedObject(asset);
            serialized.FindProperty("id").stringValue = id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssetIfDirty(asset);
            Debug.Log($"'{asset.name}' had the same ID as another asset and was given the ID '{id}'.", asset);
            return id;
        }

        private static List<T> LoadAll<T>() where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path)
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .Where(asset => asset != null)
                .ToList();
    }
}
