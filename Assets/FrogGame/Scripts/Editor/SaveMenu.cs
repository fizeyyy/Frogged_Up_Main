using System.IO;
using UnityEditor;
using UnityEngine;

namespace FrogGame.EditorTools
{
    /// <summary>Shortcuts for testing.</summary>
    public static class SaveMenu
    {
        [MenuItem("Frog Game/Delete Save File")]
        private static void Delete()
        {
            SaveManager.DeleteFiles();
            Debug.Log("Save file deleted. The next play session starts a new game.");
        }

        // A running game would write its own save again.
        [MenuItem("Frog Game/Delete Save File", true)]
        private static bool CanDelete() => !Application.isPlaying;

        [MenuItem("Frog Game/Pretend I Was Away For 1 Hour")]
        private static void RewindOneHour()
        {
            if (!File.Exists(SaveManager.SavePath))
            {
                Debug.LogWarning("There is no save file yet. Play first.");
                return;
            }
            SaveData save = JsonUtility.FromJson<SaveData>(File.ReadAllText(SaveManager.SavePath));
            save.lastPlayedUnixSeconds -= 3600;
            File.WriteAllText(SaveManager.SavePath, JsonUtility.ToJson(save, true));
            Debug.Log("Press Play to see one hour of offline earnings.");
        }

        [MenuItem("Frog Game/Pretend I Was Away For 1 Hour", true)]
        private static bool CanRewind() => !Application.isPlaying;

        [MenuItem("Frog Game/Open Save Folder")]
        private static void OpenFolder() => EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
}
