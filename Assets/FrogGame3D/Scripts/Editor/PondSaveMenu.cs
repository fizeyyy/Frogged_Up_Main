using UnityEditor;
using UnityEngine;

namespace FroggedUp.EditorTools
{
    /// <summary>Shortcuts for testing permanent progress.</summary>
    public static class PondSaveMenu
    {
        [MenuItem("Frogged Up 3D/Save/Delete Save File")]
        private static void Delete()
        {
            PondProgress.DeleteFiles();
            Debug.Log("Save file deleted. The next play session starts a new game.");
        }

        [MenuItem("Frogged Up 3D/Save/Add 5000 Coins, 200 Diamonds and 1000 Experience")]
        private static void AddCurrency()
        {
            var progress = new PondProgress();
            progress.Data.coins += 5000;
            progress.Data.diamonds += 200;
            progress.Data.experience += 1000;
            progress.Save();
        }

        /// <summary>Everything that waits for a new day believes one more day has passed. Do it twice to miss a day.</summary>
        [MenuItem("Frogged Up 3D/Save/Skip One Day")]
        private static void SkipDay()
        {
            var progress = new PondProgress();
            if (progress.Data.dailyStart > 0) progress.Data.dailyStart--;
            if (progress.Data.adDay > 0) progress.Data.adDay--;
            progress.Save();
        }

        // A running game keeps its own copy and would write it again.
        [MenuItem("Frogged Up 3D/Save/Delete Save File", true)]
        [MenuItem("Frogged Up 3D/Save/Add 5000 Coins, 200 Diamonds and 1000 Experience", true)]
        [MenuItem("Frogged Up 3D/Save/Skip One Day", true)]
        private static bool IsStopped() => !Application.isPlaying;
    }
}
