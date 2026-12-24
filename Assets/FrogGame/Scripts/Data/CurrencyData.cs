using UnityEngine;

namespace FrogGame
{
    /// <summary>Anything the player can own a quantity of: coins, gems, materials, collectibles.</summary>
    [CreateAssetMenu(menuName = "Game Data/Currency", fileName = "New Currency", order = 4)]
    public class CurrencyData : GameDataAsset
    {
        [Header("Presentation")]
        public Sprite icon;
        [Tooltip("Colour of floating text for this currency.")]
        public Color color = Color.white;
        [Tooltip("Show a counter for this currency in the HUD (coins have their own large counter).")]
        public bool showInHud = true;

        [Header("Behaviour")]
        [Tooltip("Amount given to a new player. Starting coins are set in GameConfig instead.")]
        [Min(0)] public double startingAmount;
        [Tooltip("Permanent coin bonus for every unit owned. 0.01 = +1% coins each. Useful for collectibles.")]
        [Min(0)] public float coinBonusPerUnit;
    }
}
