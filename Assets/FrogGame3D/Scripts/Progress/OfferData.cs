using FrogGame;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Coins or diamonds in the shop, paid with the other currency or given away once a day. Can be bought repeatedly.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Progress/Offer", fileName = "New Offer")]
    public class OfferData : GameDataAsset
    {
        public Sprite icon;
        public Price price;
        [Tooltip("Free, but only once a day. The price is ignored.")]
        public bool daily;
        [Header("Content")]
        [Min(0)] public int coins;
        [Min(0)] public int diamonds;
    }
}
