using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>
    /// List of all game content. The editor keeps it up to date automatically,
    /// so creating a data asset is enough to put it in the game.
    /// </summary>
    [CreateAssetMenu(menuName = "Game Data/Config/Game Database", fileName = "GameDatabase", order = 25)]
    public class GameDatabase : ScriptableObject
    {
        [Tooltip("Filled automatically with every Frog asset in the project.")]
        public List<FrogData> frogs = new List<FrogData>();
        public List<BugData> bugs = new List<BugData>();
        public List<RewardData> rewards = new List<RewardData>();
        public List<UpgradeData> upgrades = new List<UpgradeData>();
        public List<CurrencyData> currencies = new List<CurrencyData>();

        public FrogData FindFrog(string id) => Find(frogs, id);
        public RewardData FindReward(string id) => Find(rewards, id);
        public UpgradeData FindUpgrade(string id) => Find(upgrades, id);
        public CurrencyData FindCurrency(string id) => Find(currencies, id);

        private static T Find<T>(List<T> list, string id) where T : GameDataAsset
        {
            foreach (T item in list)
                if (item != null && item.Id == id) return item;
            return null;
        }
    }
}
