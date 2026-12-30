using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace FroggedUp.EditorTools
{
    /// <summary>One page for everything that has to match the accounts at AdMob, Google Play and Apple.</summary>
    public class StoreSetup : EditorWindow
    {
        private const string TestPublisher = "ca-app-pub-3940256099942544";
        private const string AdMobSettings = "Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset";

        private Vector2 scroll;

        [MenuItem("Frogged Up 3D/Ads and Purchases Setup", priority = 1)]
        private static void Open() => GetWindow<StoreSetup>("Ads and Purchases").minSize = new Vector2(460, 500);

        private static ProgressionConfig Config => AssetDatabase.FindAssets("t:ProgressionConfig")
            .Select(guid => AssetDatabase.LoadAssetAtPath<ProgressionConfig>(AssetDatabase.GUIDToAssetPath(guid))).FirstOrDefault();

        private void OnGUI()
        {
            ProgressionConfig config = Config;
            Object adMob = AssetDatabase.LoadAssetAtPath<Object>(AdMobSettings);
            if (config == null || config.ads == null || adMob == null)
            {
                EditorGUILayout.HelpBox("The game's configs were not found.", MessageType.Error);
                return;
            }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUIUtility.labelWidth = 190;

            Title("Game");
            EditorGUILayout.HelpBox("The package name is the game's address in the store, such as com.yourstudio.froggedup. Letters, digits and dots only. It can never be changed after the first upload.\nA new company name also moves the test save, so the game starts fresh in the Editor.", MessageType.None);
            PlayerSettings.companyName = Text("Company name", PlayerSettings.companyName);
            PackageName("Package name (Android)", NamedBuildTarget.Android);
            PackageName("Bundle ID (iOS)", NamedBuildTarget.iOS);
            PlayerSettings.bundleVersion = Text("Version", PlayerSettings.bundleVersion);
            PlayerSettings.Android.bundleVersionCode = Mathf.Max(1, EditorGUILayout.DelayedIntField(
                new GUIContent("Build number (Android)", "Must be higher in every upload."), PlayerSettings.Android.bundleVersionCode));

            Title("Ads (AdMob)");
            EditorGUILayout.HelpBox("App IDs contain a ~ and ad unit IDs contain a /. Test ads pay nothing; switch them off only for the store.", MessageType.None);
            var ads = new SerializedObject(config.ads);
            EditorGUILayout.PropertyField(ads.FindProperty("testAds"));
            EditorGUILayout.PropertyField(ads.FindProperty("audience"));
            EditorGUILayout.PropertyField(ads.FindProperty("highestRating"));
            var ids = new SerializedObject(adMob);
            Id("Android app ID", ids, "adMobAndroidAppId");
            Id("Android rewarded ad", ads, "android.rewarded");
            Id("Android interstitial ad", ads, "android.interstitial");
            Id("iOS app ID", ids, "adMobIOSAppId");
            Id("iOS rewarded ad", ads, "ios.rewarded");
            Id("iOS interstitial ad", ads, "ios.interstitial");
            ads.ApplyModifiedProperties();
            ids.ApplyModifiedProperties();

            Title("Products to create in the stores");
            EditorGUILayout.HelpBox("Create each one with exactly this ID, as a one-time product (Google) or consumable (Apple). The price shown here is only used in the Editor.", MessageType.None);
            foreach (OfferData offer in config.offers.Where(offer => offer != null && offer.IsPurchase))
            {
                var product = new SerializedObject(offer);
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(offer.displayName, GUILayout.Width(110));
                EditorGUILayout.SelectableLabel(offer.productId, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                if (GUILayout.Button("Copy", GUILayout.Width(50))) EditorGUIUtility.systemCopyBuffer = offer.productId;
                EditorGUILayout.PropertyField(product.FindProperty("testPrice"), GUIContent.none, GUILayout.Width(80));
                EditorGUILayout.EndHorizontal();
                product.ApplyModifiedProperties();
            }

            foreach (BuildTarget target in new[] { BuildTarget.Android, BuildTarget.iOS })
            {
                Title(target == BuildTarget.Android ? "Ready for Google Play?" : "Ready for the App Store?");
                List<string> missing = GetMissing(target, config, ids);
                EditorGUILayout.HelpBox(missing.Count == 0 ? "Everything in the project is filled in." : string.Join("\n", missing.Select(item => "- " + item)),
                    missing.Count == 0 ? MessageType.Info : MessageType.Warning);
            }
            EditorGUILayout.Space(10);
            EditorGUILayout.EndScrollView();
        }

        private static void Title(string text)
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
        }

        private static string Text(string label, string value) => EditorGUILayout.DelayedTextField(label, value).Trim();

        private static void PackageName(string label, NamedBuildTarget target)
        {
            string old = PlayerSettings.GetApplicationIdentifier(target), value = Text(label, old);
            if (value != old) PlayerSettings.SetApplicationIdentifier(target, value);
        }

        private static void Id(string label, SerializedObject asset, string field)
        {
            SerializedProperty property = asset.FindProperty(field);
            string value = Text(label, property.stringValue);
            // Copied IDs often bring spaces along.
            if (value != property.stringValue) property.stringValue = value;
        }

        /// <summary>What still differs from a build that could be sold.</summary>
        private static List<string> GetMissing(BuildTarget target, ProgressionConfig config, SerializedObject adMob)
        {
            bool android = target == BuildTarget.Android;
            var missing = new List<string>();
            string package = PlayerSettings.GetApplicationIdentifier(android ? NamedBuildTarget.Android : NamedBuildTarget.iOS);
            if (!IsPackageName(package)) missing.Add("Choose a package name of your own");
            if (config.ads.testAds) missing.Add("Test ads are on");
            missing.AddRange(GetAdProblems(target, config.ads, adMob.FindProperty(android ? "adMobAndroidAppId" : "adMobIOSAppId").stringValue));
            if (PlayerSettings.companyName == "DefaultCompany") missing.Add("Enter your company name");
            if (PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any).All(icon => icon == null)) missing.Add("Choose an app icon: Project Settings > Player > Default Icon");
            missing.Add("By hand: the address of your privacy policy, in the store and on the Settings panel in the Menu scene (Policy Address)");
            if (android && !PlayerSettings.Android.useCustomKeystore) missing.Add("Create a signing key: Project Settings > Player > Publishing Settings > Keystore Manager");
            return missing;
        }

        public static bool IsPackageName(string name) => !string.IsNullOrEmpty(name) && Regex.IsMatch(name, @"^[a-zA-Z][a-zA-Z0-9]*(\.[a-zA-Z][a-zA-Z0-9]*)+$")
            && !name.ToLowerInvariant().StartsWith("com.defaultcompany") && !name.ToLowerInvariant().StartsWith("com.yourstudio");

        /// <summary>Everything that would keep real ads from working.</summary>
        public static List<string> GetAdProblems(BuildTarget target, AdConfig ads, string appId)
        {
            var problems = new List<string>();
            AdConfig.Units units = target == BuildTarget.Android ? ads.android : ads.ios;
            Check("app ID", appId, '~');
            Check("rewarded ad ID", units.rewarded, '/');
            Check("interstitial ad ID", units.interstitial, '/');
            if (problems.Count > 0) return problems;
            if (units.rewarded == units.interstitial) problems.Add("The rewarded and the interstitial ad have the same ID");
            string publisher = appId.Split('~')[0];
            if (!units.rewarded.StartsWith(publisher + "/") || !units.interstitial.StartsWith(publisher + "/")) problems.Add("The AdMob IDs are from different accounts");
            return problems;

            void Check(string name, string id, char separator)
            {
                if (string.IsNullOrEmpty(id) || id.StartsWith(TestPublisher)) problems.Add($"Enter your AdMob {name}");
                else if (!Regex.IsMatch(id, @"^ca-app-pub-\d{16}" + separator + @"\d{10}$")) problems.Add($"The AdMob {name} looks wrong. It should be like ca-app-pub-1234567890123456{separator}1234567890");
            }
        }

        /// <summary>Stops a build whose ads could not work.</summary>
        private class BuildCheck : IPreprocessBuildWithReport
        {
            public int callbackOrder => -100;

            public void OnPreprocessBuild(BuildReport report)
            {
                BuildTarget target = report.summary.platform;
                if (target != BuildTarget.Android && target != BuildTarget.iOS || (report.summary.options & BuildOptions.Development) != 0) return;
                ProgressionConfig config = Config;
                if (config == null || config.ads == null) return;
                if (config.ads.testAds)
                {
                    Debug.LogWarning("This build shows test ads, which pay nothing. Do not release it. See Frogged Up 3D > Ads and Purchases Setup.");
                    return;
                }
                var adMob = new SerializedObject(AssetDatabase.LoadAssetAtPath<Object>(AdMobSettings));
                List<string> problems = GetAdProblems(target, config.ads, adMob.FindProperty(target == BuildTarget.Android ? "adMobAndroidAppId" : "adMobIOSAppId").stringValue);
                if (problems.Count > 0) throw new BuildFailedException("Real ads are on, but: " + string.Join("; ", problems) + ". See Frogged Up 3D > Ads and Purchases Setup.");
            }
        }
    }
}
