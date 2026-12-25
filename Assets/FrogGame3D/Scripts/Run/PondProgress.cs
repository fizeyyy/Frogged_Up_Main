using System;
using System.IO;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>What stays between runs: the level the player has reached. Separate from the 2D game's save.</summary>
    public class PondProgress
    {
        [Serializable]
        private class Data
        {
            public int level = 1;
        }

        private readonly string path;
        private Data data = new Data();

        public PondProgress()
        {
            path = Path.Combine(Application.persistentDataPath, "pond_save.json");
            try
            {
                if (File.Exists(path)) data = JsonUtility.FromJson<Data>(File.ReadAllText(path)) ?? new Data();
            }
            catch (Exception error)
            {
                Debug.LogWarning($"The save could not be read, starting a new one: {error.Message}");
                data = new Data();
            }
        }

        /// <summary>The level to play next, starting at 1.</summary>
        public int GetLevel(int levelCount) => Mathf.Clamp(data.level, 1, Mathf.Max(1, levelCount));

        public void SetLevel(int level)
        {
            if (level == data.level) return;
            data.level = level;
            Save();
        }

        private void Save()
        {
            try
            {
                // Complete before it replaces the old file, so a crash cannot leave half a save behind.
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(data));
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"The save could not be written: {error.Message}");
            }
        }
    }
}
