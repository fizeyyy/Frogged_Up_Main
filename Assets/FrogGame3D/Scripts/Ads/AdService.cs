using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// The only way the game shows ads. Lives through scene changes. On platforms without ads nothing is ever ready, so the
    /// game simply does not offer any.
    /// </summary>
    public class AdService : MonoBehaviour
    {
        private static AdService instance;

        private IAdNetwork network;
        private AdPacing pacing;
        private bool started, showing;

        /// <summary>Whether this platform has ads at all.</summary>
        public bool IsSupported => network != null;
        public bool HasRewarded => IsReady(AdKind.Rewarded);
        public bool NeedsPrivacyButton => started && network.NeedsPrivacyButton;

        /// <param name="config">Null = the game has no ads.</param>
        public static AdService Get(AdConfig config)
        {
            if (instance != null) return instance;
            instance = new GameObject("Ads").AddComponent<AdService>();
            DontDestroyOnLoad(instance.gameObject);
            if (config == null) return instance;
            instance.pacing = new AdPacing(config, Time.realtimeSinceStartup);
#if UNITY_EDITOR
            instance.network = new EditorAds();
#elif UNITY_ANDROID || UNITY_IOS
            instance.network = new AdMobNetwork(config);
#endif
            return instance;
        }

        /// <summary>May show a question about privacy, so it belongs in the menu and not in a battle.</summary>
        public void Begin()
        {
            if (!IsSupported) return;
            started = true;
            network.Begin();
        }

        public void ShowPrivacyOptions()
        {
            if (NeedsPrivacyButton) network.ShowPrivacyOptions();
        }

        /// <param name="done">True when the player has earned the reward.</param>
        public void ShowRewarded(Action<bool> done)
        {
            if (!HasRewarded)
            {
                done(false);
                return;
            }
            Show(AdKind.Rewarded, earned =>
            {
                if (earned) pacing.Watched();
                done(earned);
            });
        }

        public void StartRun() => pacing?.StartRun();
        public void EndRun(float seconds) => pacing?.EndRun(seconds);

        /// <summary>Shows an ad if it is time for one, then goes on in any case.</summary>
        public void Interrupt(Action then)
        {
            if (!IsReady(AdKind.Interstitial) || !pacing.IsDue(Time.realtimeSinceStartup))
            {
                then();
                return;
            }
            Show(AdKind.Interstitial, _ =>
            {
                pacing.Shown(Time.realtimeSinceStartup);
                then();
            });
        }

        private bool IsReady(AdKind kind) => started && !showing && network.IsReady(kind);

        private void Show(AdKind kind, Action<bool> done)
        {
            showing = true;
            AudioListener.pause = true;
            network.Show(kind, earned =>
            {
                showing = false;
                AudioListener.pause = false;
                done(earned);
            });
        }

        private void Update()
        {
            if (started) network.Tick();
        }
    }
}
