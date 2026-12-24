using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Reads and writes the JSON save file and gathers state from every registered system.</summary>
    public class SaveManager : MonoBehaviour
    {
        private const string FileName = "frog_save.json";

        private readonly List<ISaveable> saveables = new List<ISaveable>();
        private float autosaveInterval = 20f;
        private float timer;
        private bool ready;
        private bool saveRequested;

        public static string SavePath => Path.Combine(Application.persistentDataPath, FileName);
        private static string BackupPath => SavePath + ".bak";

        public static long UnixNow => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public void Initialize(GameConfig config, GameEvents events, params ISaveable[] systems)
        {
            autosaveInterval = config.autosaveSeconds;
            saveables.Clear();
            saveables.AddRange(systems);
            // Saved at the end of the frame, once all systems have reacted.
            events.OnFrogPurchased += _ => saveRequested = true;
            events.OnFrogDied += _ => saveRequested = true;
            events.OnUpgradePurchased += (_, __) => saveRequested = true;
            events.OnMainFrogUpgraded += _ => saveRequested = true;
        }

        /// <summary>Restores all systems. Returns null when starting a new game.</summary>
        public SaveData LoadAll()
        {
            SaveData save = ReadFile(SavePath) ?? ReadFile(BackupPath);
            SaveData state = save ?? new SaveData();
            foreach (ISaveable system in saveables) system.RestoreState(state);
            ready = true;
            return save;
        }

        public void SaveNow()
        {
            if (!ready) return;
            timer = 0;
            saveRequested = false;

            var save = new SaveData { lastPlayedUnixSeconds = UnixNow };
            foreach (ISaveable system in saveables) system.CaptureState(save);

            try
            {
                // Write to a temporary file first so a crash can never destroy the previous save.
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(save, true));
                if (File.Exists(SavePath)) File.Copy(SavePath, BackupPath, true);
                File.Copy(temp, SavePath, true);
                File.Delete(temp);
            }
            catch (Exception e)
            {
                Debug.LogError($"Could not write the save file: {e.Message}");
            }
        }

        /// <summary>Deletes the save and prevents this session from writing it again.</summary>
        public void DeleteAndStop()
        {
            ready = false;
            DeleteFiles();
        }

        public static void DeleteFiles()
        {
            File.Delete(SavePath);
            File.Delete(BackupPath);
        }

        private void LateUpdate()
        {
            if (!ready) return;
            timer += Time.unscaledDeltaTime;
            if (saveRequested || timer >= autosaveInterval) SaveNow();
        }

        private static SaveData ReadFile(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                SaveData save = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return save != null && save.lastPlayedUnixSeconds > 0 ? save : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Save file {path} is unreadable and will be skipped: {e.Message}");
                return null;
            }
        }
    }
}
