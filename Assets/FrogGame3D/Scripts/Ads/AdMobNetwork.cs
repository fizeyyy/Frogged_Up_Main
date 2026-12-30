#if UNITY_ANDROID || UNITY_IOS
using System;
using System.Collections.Concurrent;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Ads from Google AdMob. Keeps one ad of each kind loaded, and asks for consent with Google's own form.</summary>
    public class AdMobNetwork : IAdNetwork
    {
#if UNITY_ANDROID
        private const string TestRewarded = "ca-app-pub-3940256099942544/5224354917", TestInterstitial = "ca-app-pub-3940256099942544/1033173712";
#else
        private const string TestRewarded = "ca-app-pub-3940256099942544/1712485313", TestInterstitial = "ca-app-pub-3940256099942544/4411468910";
#endif
        /// <summary>Google throws ads away after an hour.</summary>
        private const float Lifetime = 55 * 60;
        private const float LongestPause = 120;

        /// <summary>One loaded ad, or the wait for it.</summary>
        private class Slot
        {
            private readonly Action load;
            private readonly Func<bool> canShow;
            private float loadedAt, retryAt;
            private int failures;
            private bool loading;

            public Slot(Action loadAd, Func<bool> canShowAd)
            {
                load = loadAd;
                canShow = canShowAd;
            }

            public bool IsReady => !loading && canShow() && Time.realtimeSinceStartup - loadedAt < Lifetime;

            public void Tick()
            {
                if (loading || IsReady || Time.realtimeSinceStartup < retryAt) return;
                loading = true;
                load();
            }

            public void Finish(bool success)
            {
                loading = false;
                loadedAt = Time.realtimeSinceStartup;
                failures = success ? 0 : failures + 1;
                // Without a connection it asks less and less often.
                retryAt = success ? 0 : loadedAt + Mathf.Min(LongestPause, Mathf.Pow(2, Mathf.Min(failures, 10)));
            }
        }

        private readonly ConcurrentQueue<Action> calls = new ConcurrentQueue<Action>();
        private readonly AdConfig config;
        private readonly string rewardedId, interstitialId;
        private readonly Slot rewardedSlot, interstitialSlot;
        private RewardedAd rewarded;
        private InterstitialAd interstitial;
        private Action<bool> shown;
        private bool asking, initializing, ready, earned;

        public AdMobNetwork(AdConfig adConfig)
        {
            config = adConfig;
#if UNITY_ANDROID
            AdConfig.Units units = config.android;
#else
            AdConfig.Units units = config.ios;
#endif
            // Tapping your own real ads gets an AdMob account closed, so development builds never load them.
            bool test = config.testAds || Debug.isDebugBuild;
            if (test) Debug.Log("AdMob shows test ads, which pay nothing.");
            else if (string.IsNullOrEmpty(units.rewarded) || string.IsNullOrEmpty(units.interstitial))
                Debug.LogError("The ad unit IDs are missing in the Ads asset, so there will be no ads.");
            rewardedId = test ? TestRewarded : units.rewarded;
            interstitialId = test ? TestInterstitial : units.interstitial;
            rewardedSlot = new Slot(LoadRewarded, () => rewarded != null && rewarded.CanShowAd());
            interstitialSlot = new Slot(LoadInterstitial, () => interstitial != null && interstitial.CanShowAd());
        }

        public bool NeedsPrivacyButton => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void ShowPrivacyOptions() => ConsentForm.ShowPrivacyOptionsForm(error => Report("The privacy form", error));

        public void Begin()
        {
            if (initializing || asking) return;
            asking = true;
            ConsentInformation.Update(new ConsentRequestParameters { TagForUnderAgeOfConsent = config.audience == AdConfig.Audience.Children }, updateError => OnMain(() =>
            {
                Report("The consent", updateError);
                if (updateError != null)
                {
                    asking = false;
                    Initialize();
                    return;
                }
                ConsentForm.LoadAndShowConsentFormIfRequired(formError => OnMain(() =>
                {
                    Report("The consent form", formError);
                    asking = false;
                    Initialize();
                }));
            }));
            // An answer from an earlier session still counts.
            Initialize();
        }

        private void Initialize()
        {
            if (initializing || !ConsentInformation.CanRequestAds()) return;
            initializing = true;
            MobileAds.SetiOSAppPauseOnBackground(true);
            // Before the first ad is loaded, so it already counts for that one.
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                AgeRestrictedTreatment = config.audience switch
                {
                    AdConfig.Audience.Children => AgeRestrictedTreatment.Child,
                    AdConfig.Audience.Teens => AgeRestrictedTreatment.Teen,
                    _ => AgeRestrictedTreatment.Unspecified
                },
                MaxAdContentRating = config.highestRating switch
                {
                    AdConfig.Rating.G => MaxAdContentRating.G,
                    AdConfig.Rating.PG => MaxAdContentRating.PG,
                    AdConfig.Rating.T => MaxAdContentRating.T,
                    _ => MaxAdContentRating.MA
                }
            });
            MobileAds.Initialize(status => OnMain(() =>
            {
                ready = status != null;
                // The next visit to the menu tries again.
                if (!ready) initializing = false;
            }));
        }

        public void Tick()
        {
            while (calls.TryDequeue(out Action call)) call();
            if (!ready || shown != null) return;
            rewardedSlot.Tick();
            interstitialSlot.Tick();
        }

        public bool IsReady(AdKind kind) => ready && shown == null && (kind == AdKind.Rewarded ? rewardedSlot : interstitialSlot).IsReady;

        public void Show(AdKind kind, Action<bool> done)
        {
            shown = done;
            earned = false;
            if (kind == AdKind.Rewarded) rewarded.Show(_ => OnMain(() => earned = true));
            else interstitial.Show();
        }

        private void LoadRewarded()
        {
            rewarded?.Destroy();
            rewarded = null;
            RewardedAd.Load(rewardedId, new AdRequest(), (ad, error) => OnMain(() =>
            {
                rewarded = error == null ? ad : null;
                if (rewarded != null)
                {
                    rewarded.OnAdFullScreenContentClosed += () => OnMain(Finish);
                    rewarded.OnAdFullScreenContentFailed += _ => OnMain(Finish);
                }
                rewardedSlot.Finish(rewarded != null);
            }));
        }

        private void LoadInterstitial()
        {
            interstitial?.Destroy();
            interstitial = null;
            InterstitialAd.Load(interstitialId, new AdRequest(), (ad, error) => OnMain(() =>
            {
                interstitial = error == null ? ad : null;
                if (interstitial != null)
                {
                    interstitial.OnAdFullScreenContentClosed += () => OnMain(Finish);
                    interstitial.OnAdFullScreenContentFailed += _ => OnMain(Finish);
                }
                interstitialSlot.Finish(interstitial != null);
            }));
        }

        private void Finish()
        {
            Action<bool> done = shown;
            shown = null;
            done?.Invoke(earned);
        }

        /// <summary>Google answers on threads of its own.</summary>
        private void OnMain(Action call) => calls.Enqueue(call);

        private static void Report(string what, FormError error)
        {
            if (error != null) Debug.LogWarning($"{what} failed: {error.Message}");
        }
    }
}
#endif
