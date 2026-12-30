using System;
using System.IO;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Reads and writes the save file of the 3D game. Separate from the 2D game's save. PlayerAccount holds the rules.</summary>
    public class PondProgress
    {
        private readonly string path;
        private string BackupPath => path + ".bak";

        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "pond_save.json");

        public PondSave Data { get; }

        /// <param name="file">Only for tests. Normally the player's save.</param>
        public PondProgress(string file = null)
        {
            path = file ?? DefaultPath;
            Data = Read(path) ?? Read(BackupPath) ?? new PondSave();
        }

        /// <summary>Returns whether it was written.</summary>
        public bool Save()
        {
            try
            {
                // Complete before it replaces the old file, so a crash cannot leave half a save behind.
                string temporary = path + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(Data));
                if (File.Exists(path)) File.Replace(temporary, path, BackupPath);
                else File.Move(temporary, path);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"The save could not be written: {error.Message}");
                return false;
            }
        }

        public static void DeleteFiles()
        {
            File.Delete(DefaultPath);
            File.Delete(DefaultPath + ".bak");
        }

        private static PondSave Read(string file)
        {
            try
            {
                return File.Exists(file) ? JsonUtility.FromJson<PondSave>(File.ReadAllText(file)) : null;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"The save {file} could not be read: {error.Message}");
                return null;
            }
        }
    }
}
