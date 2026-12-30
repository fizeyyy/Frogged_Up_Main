using FrogGame;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Coins or diamonds in the shop, paid with the other currency, with real money, or by watching an ad. Can be bought repeatedly.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Progress/Offer", fileName = "New Offer")]
    public class OfferData : GameDataAsset
    {
        public Sprite icon;
        public Price price;
        [Header("Real money")]
        [Tooltip("The product ID in the Google Play Console and in App Store Connect. The price is ignored: the stores decide it. Empty = not sold for real money.")]
        public string productId;
        [Tooltip("Shown only in the Editor.")]
        public string testPrice;
        [Header("Ads")]
        [Tooltip("Free for watching an ad, this many times a day. The price is ignored. 0 = not for ads.")]
        [Min(0)] public int adsPerDay;
        [Header("Content")]
        [Min(0)] public int coins;
        [Min(0)] public int diamonds;

        public bool NeedsAd => adsPerDay > 0;
        public bool IsPurchase => !string.IsNullOrEmpty(productId);
    }
}
