using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FrogGame;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FroggedUp.EditorTools
{
    /// <summary>
    /// Shows the whole game's balance on one page. The tables edit the bugs, frogs, cards and prices themselves, so every value
    /// exists only once.
    /// </summary>
    [CustomEditor(typeof(PondBalance))]
    public class PondBalanceEditor : Editor
    {
        private const float NameShare = 0.26f;

        private struct Column
        {
            public readonly string Field, Label;
            public Column(string field, string label) { Field = field; Label = label; }
        }

        private struct Row
        {
            public string Name;
            /// <summary>What the numbers belong to.</summary>
            public Object Asset;
            /// <summary>What a click on the name shows.</summary>
            public Object Shown;
        }

        private static readonly Column[] HeroColumns =
        {
            new Column("maximumHealth", "Health"), new Column("moveSpeed", "Speed"), new Column("swordDamage", "Damage"), new Column("swordInterval", "Seconds"),
            new Column("swordRange", "Range"), new Column("criticalChance", "Critical"), new Column("criticalMultiplier", "x Critical"), new Column("pickupRadius", "Pickup")
        };
        private static readonly Column[] EnemyColumns =
        {
            new Column("maximumHealth", "Health"), new Column("moveSpeed", "Speed"), new Column("attackDamage", "Bite"), new Column("attackInterval", "Seconds"),
            new Column("experience", "XP"), new Column("coins", "Coins"), new Column("coinChance", "Chance")
        };
        private static readonly Column[] BossAttackColumns =
        {
            new Column("chargeDamage", "Charge"), new Column("slamDamage", "Slam"), new Column("volleyDamage", "Volley"), new Column("barrageDamage", "Barrage"),
            new Column("recoverSeconds", "Pause"), new Column("stunSeconds", "Stunned"), new Column("attacksPerSummon", "Summon"), new Column("helperDamage", "Frogs")
        };
        private static readonly Column[] BossDefenseColumns =
        {
            new Column("frontDamage", "Front"), new Column("frontAngle", "Angle"), new Column("attacksUntilTired", "Tired"), new Column("repeatFactor", "Repeat")
        };
        private static readonly Column[] BossMoveColumns =
        {
            new Column("damage", "Damage"), new Column("warning", "Warning"), new Column("weights.Array.data[0]", "Phase 1"), new Column("weights.Array.data[1]", "Phase 2"),
            new Column("weights.Array.data[2]", "Phase 3")
        };
        private static readonly Column[] FrogColumns =
        {
            new Column("damage", "Damage"), new Column("attackInterval", "Seconds"), new Column("range", "Range"), new Column("maximumCount", "Max"),
            new Column("staySeconds", "Stays s")
        };
        private static readonly Column[] FrogAttackColumns =
        {
            new Column("chains", "Chains"), new Column("chainDamage", "x Chain"), new Column("goldRadius", "Gold"), new Column("pierce", "Pierce"),
            new Column("explosionRadius", "Blast"), new Column("frostRadius", "Frost"), new Column("frostSeconds", "Frozen s")
        };
        private static readonly Column[] CardColumns =
        {
            new Column("weight", "Chance"), new Column("minimumHeroLevel", "From level"), new Column("amount", "Effect"), new Column("points", "Heal"),
            new Column("share", "Heal share"), new Column("maximumLevel", "Max")
        };
        private static readonly Column[] UpgradeColumns =
        {
            new Column("requiredLevel", "Level"), new Column("baseCost", "Price"), new Column("costGrowth", "x Level"), new Column("amountPerLevel", "Effect"),
            new Column("maximumLevel", "Max")
        };
        private static readonly Column[] ShopColumns =
        {
            new Column("requiredLevel", "Level"), new Column("price.amount", "Price"), new Column("price.currency", "Currency")
        };
        private static readonly Column[] OfferColumns =
        {
            new Column("coins", "Coins"), new Column("diamonds", "Diamonds"), new Column("price.amount", "Price"), new Column("price.currency", "Currency"),
            new Column("adsPerDay", "Ads / day")
        };
        private static readonly string[] SpawnFields = { "bugsPerSecond", "groupSizeOverTime", "maximumAliveOverTime", "enemies" };
        private static readonly string[] RunFields = { "health", "damage", "healthPerPond", "damagePerPond", "bosses" };
        private static readonly string[] LevelFields =
        {
            "firstLevel", "levelGrowth", "maximumLevel", "levelCoins", "levelCoinsGrowth", "levelDiamonds", "fifthLevelDiamonds", "experiencePerKill",
            "bossExperience", "winExperience", "firstWinDiamonds", "repeatWinDiamonds", "frogSlots", "abilitySlots", "ranks"
        };
        private static readonly string[] AdFields =
            { "reviveHealth", "reviveShield", "reviveRadius", "revivePush", "runsBetween", "secondsBetween", "minimumRunSeconds" };
        private static readonly float[] PreviewMinutes = { 0, 3, 6, 10 };

        private readonly Dictionary<Object, SerializedObject> open = new Dictionary<Object, SerializedObject>();
        private ProgressionConfig progression;
        private RunConfig run;
        private CardLibrary library;
        private SpawnConfig spawns;

        [MenuItem("Frogged Up 3D/Master Balance", priority = 0)]
        private static void OpenPage()
        {
            PondBalance balance = Find<PondBalance>();
            if (balance == null) return;
            Selection.activeObject = balance;
            // A window of its own, because the tables need more room than most inspectors have.
            EditorUtility.OpenPropertyEditor(balance);
        }

        private void OnEnable()
        {
            progression = Find<ProgressionConfig>();
            run = Find<RunConfig>();
            library = Find<CardLibrary>();
            // The tutorial battles have spawn configs of their own.
            OnboardingConfig onboarding = progression != null ? progression.onboarding : null;
            spawns = FindAll<SpawnConfig>().FirstOrDefault(item => onboarding == null || item != onboarding.firstBattle.spawns && item != onboarding.secondBattle.spawns);
        }

        private static IEnumerable<T> FindAll<T>() where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name).Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid))).Where(item => item != null);

        private static T Find<T>() where T : Object => FindAll<T>().FirstOrDefault();

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.Space(10);
            if (progression == null || run == null || library == null || spawns == null)
            {
                EditorGUILayout.HelpBox("Some of the game's configs were not found.", MessageType.Warning);
                return;
            }
            if (Section("Preview: strength in every level", true)) DrawPreview((PondBalance)target);
            if (Section("Hero", true)) Table(new[] { new Row { Name = "Main frog", Asset = progression.hero, Shown = progression.hero } }, HeroColumns,
                "Before upgrades and cards. Seconds = time between swings. Critical 0.1 = 10%.");

            if (Section("Bugs", true)) Table(spawns.enemies.Select(entry => entry.enemy).Where(bug => bug != null).Select(bug => ToRow(bug, bug.displayName)), EnemyColumns,
                "At the start of level 1. Seconds = time between bites. XP = for hero levels in the battle. Chance = to drop coins.");
            if (Section("Bosses", true))
            {
                IEnumerable<EnemyData> bosses = run.bosses.Where(boss => boss != null).ToList();
                Table(bosses.Select(boss => ToRow(boss, boss.displayName)), EnemyColumns, "In the order of the levels.");
                EditorGUILayout.Space(4);
                Table(bosses.Select(boss => Part<BossBrain>(boss.prefab, boss.displayName)), BossAttackColumns,
                    "Damage of the attacks; some bosses do not use all of them. Pause = seconds after an attack. Stunned = seconds after a charge. Summon = attacks between two summons. Frogs 0.5 = helper frogs do half damage.");
                EditorGUILayout.Space(4);
                Table(bosses.SelectMany(GetMoves), BossMoveColumns,
                    "Attacks only one boss has. Warning = seconds to get out of the red. Phase = how often it is used there compared to the others; 0 = never.");
                EditorGUILayout.Space(4);
                Table(bosses.Select(boss => Part<BossBrain>(boss.prefab, boss.displayName)), BossDefenseColumns,
                    "Front 0.3 = hits from the front do 30% damage, within Angle degrees to each side. Tired = attacks until it needs a rest, 0 = never. Repeat = how likely the same attack comes twice in a row.");
            }
            if (Section("How the battle gets harder", false))
            {
                EditorGUILayout.HelpBox("Curves: x = minutes. Health and Damage multiply the normal bugs. Per Pond is added for every further level, also for the boss.", MessageType.None);
                Fields(run, RunFields);
                Fields(spawns, SpawnFields);
            }

            if (Section("Helper frogs", true))
            {
                List<HelperFrogData> frogs = library.cards.OfType<HelperCard>().Select(card => card.frog).Where(frog => frog != null).ToList();
                Table(frogs.Select(frog => ToRow(frog, frog.displayName)), FrogColumns, "Seconds = time between attacks. Max = frogs of this kind at once. Stays = seconds a frog from a card stays, 0 = the whole battle.");
                EditorGUILayout.Space(4);
                Table(frogs.Select(frog => Part<HelperAttack>(frog.prefab, frog.displayName)), FrogAttackColumns, "What is special about each attack. Gold, Blast and Frost are sizes.");
            }
            if (Section("Level-up cards", true))
            {
                Fields(library, new[] { "maximumPerCategory" });
                Table(library.cards.Append(library.fallback).Where(card => card != null).Select(card => ToRow(card, card.title)), CardColumns,
                    "Chance = compared with the others, 0 = never. Effect 0.2 = +20% per level, or whole points for health, shurikens and chains.");
            }

            if (Section("Hero upgrades", true))
            {
                Table(progression.upgrades.Select(item => ToRow(item, item.displayName)), UpgradeColumns,
                    "Level = needed player level. x Level = price growth. Effect 0.08 = +8% per level; health is whole points.");
                float factor = ((PondBalance)target).upgradePrices;
                long total = progression.upgrades.Sum(item => Enumerable.Range(0, item.maximumLevel).Sum(level => (long)item.GetCost(level, factor)));
                EditorGUILayout.LabelField("Everything at its maximum costs", $"{total:N0} coins");
            }
            if (Section("Player level and rewards", false)) Fields(progression, LevelFields);
            if (Section("Frogs and abilities to unlock", false)) Table(progression.unlocks.Select(item => ToRow(item, item.displayName)), ShopColumns,
                "Level = needed player level. Not used by what is owned from the start.");
            if (Section("Skins, hats, capes and blades", false)) Table(progression.cosmetics.Select(item => ToRow(item, item.displayName)), ShopColumns,
                "Level = needed player level. Not used by what is owned from the start.");
            if (Section("Treasury", false)) Table(progression.offers.Select(item => ToRow(item, item.displayName)), OfferColumns,
                "Packs for real money get their price in the Google Play Console and App Store Connect. If you change a content, change the name and description too.");
            if (Section("Daily rewards", false)) Fields(progression, new[] { "dailyRewards" });
            if (progression.ads != null && Section("Ads and revival", false)) Fields(progression.ads, AdFields);
            if (progression.onboarding != null && Section("Tutorial battles", false)) Fields(progression.onboarding, new[] { "firstBattle", "secondBattle" });
        }

        private static bool Section(string title, bool openAtFirst)
        {
            EditorGUILayout.Space(6);
            string key = "PondBalance." + title;
            bool was = SessionState.GetBool(key, openAtFirst), now = EditorGUILayout.Foldout(was, title, true, EditorStyles.foldoutHeader);
            if (now != was) SessionState.SetBool(key, now);
            return now;
        }

        private static Row ToRow(Object asset, string name) => new Row { Name = name, Asset = asset, Shown = asset };

        private static IEnumerable<Row> GetMoves(EnemyData boss) => boss.prefab == null ? Enumerable.Empty<Row>() : boss.prefab.GetComponents<BossMove>()
            .Select(move => new Row { Name = $"{boss.displayName}: {move.GetType().Name.Replace("Move", "")}", Asset = move, Shown = boss.prefab });

        /// <summary>A script on a prefab.</summary>
        private static Row Part<T>(Component prefab, string name) where T : Component =>
            new Row { Name = name, Asset = prefab != null ? prefab.GetComponentInChildren<T>(true) : null, Shown = prefab };

        private SerializedObject Open(Object asset)
        {
            if (!open.TryGetValue(asset, out SerializedObject serialized)) open[asset] = serialized = new SerializedObject(asset);
            serialized.Update();
            return serialized;
        }

        private void Fields(Object asset, string[] fields)
        {
            SerializedObject serialized = Open(asset);
            foreach (string field in fields) EditorGUILayout.PropertyField(serialized.FindProperty(field));
            serialized.ApplyModifiedProperties();
        }

        private void Table(IEnumerable<Row> rows, Column[] columns, string help)
        {
            EditorGUILayout.HelpBox(help, MessageType.None);
            Header(columns.Select(column => column.Label).ToArray());
            foreach (Row row in rows)
            {
                Rect line = EditorGUILayout.GetControlRect();
                // Clicking the name shows the asset in the project window.
                if (GUI.Button(new Rect(line.x, line.y, line.width * NameShare, line.height), row.Name, EditorStyles.label)) EditorGUIUtility.PingObject(row.Shown);
                if (row.Asset == null) continue;
                SerializedObject serialized = Open(row.Asset);
                for (int i = 0; i < columns.Length; i++)
                {
                    // Not every card heals and not every frog freezes.
                    SerializedProperty property = serialized.FindProperty(columns[i].Field);
                    if (property != null) DrawCell(Cell(line, i, columns.Length), property, row.Asset.GetType());
                }
                serialized.ApplyModifiedProperties();
            }
        }

        private static void Header(string[] labels)
        {
            Rect line = EditorGUILayout.GetControlRect();
            for (int i = 0; i < labels.Length; i++) EditorGUI.LabelField(Cell(line, i, labels.Length), labels[i], EditorStyles.miniLabel);
        }

        /// <summary>
        /// Draws only the value. A PropertyField would also draw the field's [Header] inside the cell and push the number out of view.
        /// </summary>
        private static void DrawCell(Rect cell, SerializedProperty property, Type owner)
        {
            GetLimits(owner, property.propertyPath, out float minimum, out float maximum);
            EditorGUI.BeginProperty(cell, GUIContent.none, property);
            EditorGUI.BeginChangeCheck();
            if (property.propertyType == SerializedPropertyType.Enum)
            {
                int value = EditorGUI.Popup(cell, property.enumValueIndex, property.enumDisplayNames);
                if (EditorGUI.EndChangeCheck()) property.enumValueIndex = value;
            }
            else if (property.propertyType == SerializedPropertyType.Integer)
            {
                int value = EditorGUI.IntField(cell, property.intValue);
                if (EditorGUI.EndChangeCheck()) property.intValue = (int)Math.Clamp((double)value, minimum, maximum);
            }
            else
            {
                float value = EditorGUI.FloatField(cell, property.floatValue);
                if (EditorGUI.EndChangeCheck()) property.floatValue = Mathf.Clamp(value, minimum, maximum);
            }
            EditorGUI.EndProperty();
        }

        /// <summary>The limits from [Min] and [Range], which only work by themselves in a PropertyField.</summary>
        private static void GetLimits(Type owner, string path, out float minimum, out float maximum)
        {
            minimum = int.MinValue;
            maximum = int.MaxValue;
            // Numbers in a list have no limits of their own.
            if (path.Contains(".Array."))
            {
                minimum = 0;
                return;
            }
            FieldInfo field = null;
            foreach (string part in path.Split('.'))
            {
                Type type = field != null ? field.FieldType : owner;
                field = null;
                // Private fields are only found in the class that declares them.
                for (; type != null && field == null; type = type.BaseType)
                    field = type.GetField(part, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field == null) return;
            }
            if (field.GetCustomAttribute<MinAttribute>() is MinAttribute limit) minimum = limit.min;
            if (field.GetCustomAttribute<RangeAttribute>() is RangeAttribute range)
            {
                minimum = range.min;
                maximum = range.max;
            }
        }

        private static Rect Cell(Rect row, int index, int count)
        {
            float width = row.width * (1 - NameShare) / count;
            return new Rect(row.x + row.width * NameShare + index * width, row.y, width - 3, row.height);
        }

        private void DrawPreview(PondBalance balance)
        {
            EditorGUILayout.HelpBox("With the difficulty above. Bugs = health and damage of normal bugs after some minutes, compared with the table.", MessageType.None);
            Header(new[] { "Boss health", "Boss damage" }.Concat(PreviewMinutes.Select(minutes => $"Bugs {minutes:0} min")).ToArray());
            for (int level = 1; level <= run.LevelCount; level++)
            {
                EnemyData boss = run.bosses[level - 1];
                if (boss == null) continue;
                Rect line = EditorGUILayout.GetControlRect();
                EditorGUI.LabelField(new Rect(line.x, line.y, line.width * NameShare, line.height), $"{level}  {boss.displayName}");
                var values = new List<string> { (boss.maximumHealth * balance.GetBossHealth(run, level)).ToString("N0"), "x" + balance.GetBossDamage(run, level).ToString("0.00") };
                foreach (float minutes in PreviewMinutes)
                    values.Add($"x{balance.GetBugHealth(run, level, minutes):0.0} / x{balance.GetBugDamage(run, level, minutes):0.0}");
                for (int i = 0; i < values.Count; i++) EditorGUI.LabelField(Cell(line, i, values.Count), values[i]);
            }
        }
    }
}
