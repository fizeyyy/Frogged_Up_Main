using System;

namespace FroggedUp
{
    public enum AdKind { Rewarded, Interstitial }

    /// <summary>A source of ads. Everything is called, and calls back, on the main thread.</summary>
    public interface IAdNetwork
    {
        /// <summary>Asks for consent where the law wants it, then starts loading. Can be called again if that did not work.</summary>
        void Begin();
        void Tick();
        bool IsReady(AdKind kind);
        /// <param name="done">Called exactly once, when the ad is gone. True when the player has earned the reward.</param>
        void Show(AdKind kind, Action<bool> done);
        /// <summary>The player must be able to change the consent.</summary>
        bool NeedsPrivacyButton { get; }
        void ShowPrivacyOptions();
    }
}
