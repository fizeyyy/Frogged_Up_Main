using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace FrogGame.EditorTools
{
    /// <summary>
    /// Shows the whole game's balance on one page. The tables edit the frog, upgrade and bug assets themselves,
    /// so every value exists only once.
    /// </summary>
    [CustomEditor(typeof(MasterBalance))]
    public class MasterBalanceEditor : Editor
    {
        private struct Column
        {
            public string Field, Label;
            public Column(string field, string label) { Field = field; Label = label; }
        }

        private static readonly Column[] FrogColumns =
        {
            new Column("unlockStage", "Stage"), new Column("purchaseCost", "Price"), new Column("costGrowthPerOwned", "x Each"),
            new Column("baseDamage", "Damage"), new Column("attackInterval", "Seconds"), new Column("maximumLifespan", "Health")
        };
        private static readonly Column[] UpgradeColumns =
        {
            new Column("unlockStage", "Stage"), new Column("baseCost", "Price"), new Column("costMultiplier", "x Level"),
            new Column("effectPerLevel", "Effect"), new Column("maximumLevel", "Max")
        };
        private static readonly Column[] BugColumns =
        {
            new Column("firstStage", "Stage"), new Column("spawnWeight", "Chance"), new Column("maximumTaps", "Taps"),
            new Column("health", "Health"), new Column("biteDamage", "Bite"), new Column("movementSpeed", "Speed"),
            new Column("baseCoinReward", "Coins")
        };
        private static readonly string[] GameFields =
            { "startingCoins", "globalCoinMultiplier", "startingFrogSlots", "maximumFrogSlots", "maximumActiveBugs",
              "offlineEarningPercentage", "maximumOfflineHours" };
        private static readonly string[] EconomyFields =
            { "frogCostMultiplier", "frogCostGrowthPerFrog", "upgradeCostMultiplier", "releaseRefund" };
        private static readonly string[] HeroFields = { "costCurrency", "levels" };
        private static readonly int[] PreviewStages = { 1, 5, 10, 15, 20, 30, 50 };

        private readonly Dictionary<Object, SerializedObject> open = new Dictionary<Object, SerializedObject>();
        private GameDatabase database;
        private GameConfig config;
        private MainFrogLevels heroLevels;

        private void OnEnable()
        {
            database = Find<GameDatabase>();
            config = Find<GameConfig>();
            heroLevels = Find<MainFrogLevels>();
        }

        private static T Find<T>() where T : Object
        {
            string[] guids = AssetDatabase.FindAssets("t:" + typeof(T).Name);
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            DrawPreview((MasterBalance)target);
            if (config != null)
            {
                Title("Economy");
                Fields(config, GameFields);
                if (config.economy != null) Fields(config.economy, EconomyFields);
            }
            if (heroLevels != null)
            {
                Title("Main Frog Levels");
                Fields(heroLevels, HeroFields);
            }
            if (database == null) return;
            Table("Frogs", database.frogs, FrogColumns, "Stage = unlock stage. x Each = price growth per frog of that kind. Seconds = time between attacks.");
            Table("Upgrades", database.upgrades, UpgradeColumns, "Stage = unlock stage. x Level = price growth per level. Effect 0.1 = +10% per level. Max 0 = no limit.");
            Table("Bugs", database.bugs, BugColumns, "Stage = first stage it appears. Chance 0 = never appears by itself. Taps = most taps it can survive.");
        }

        private static void Title(string text)
        {
            EditorGUILayout.Space(12);
            EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
        }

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

        private void Table<T>(string title, List<T> assets, Column[] columns, string help) where T : GameDataAsset
        {
            Title(title);
            EditorGUILayout.HelpBox(help, MessageType.None);
            Rect row = EditorGUILayout.GetControlRect();
            for (int i = 0; i < columns.Length; i++)
                EditorGUI.LabelField(Cell(row, i, columns.Length), columns[i].Label, EditorStyles.miniLabel);
            foreach (T asset in assets)
            {
                if (asset == null) continue;
                SerializedObject serialized = Open(asset);
                row = EditorGUILayout.GetControlRect();
                // Clicking the name shows the asset in the project window.
                if (GUI.Button(new Rect(row.x, row.y, row.width * 0.3f, row.height), asset.displayName, EditorStyles.label))
                    EditorGUIUtility.PingObject(asset);
                for (int i = 0; i < columns.Length; i++)
                    NumberCell(Cell(row, i, columns.Length), serialized.FindProperty(columns[i].Field), typeof(T));
                serialized.ApplyModifiedProperties();
            }
        }

        /// <summary>
        /// Draws only the number. A PropertyField would also draw the field's [Header] inside the cell and push the number out of view.
        /// </summary>
        private static void NumberCell(Rect cell, SerializedProperty property, System.Type owner)
        {
            var limit = (MinAttribute)System.Attribute.GetCustomAttribute(owner.GetField(property.name), typeof(MinAttribute));
            float minimum = limit != null ? limit.min : float.MinValue;
            EditorGUI.BeginProperty(cell, GUIContent.none, property);
            EditorGUI.BeginChangeCheck();
            if (property.propertyType == SerializedPropertyType.Integer)
            {
                int value = EditorGUI.IntField(cell, property.intValue);
                if (EditorGUI.EndChangeCheck()) property.intValue = limit != null ? Mathf.Max((int)minimum, value) : value;
            }
            else if (property.numericType == SerializedPropertyNumericType.Float)
            {
                // As a double, 1.7 would show as 1.700000047.
                float value = EditorGUI.FloatField(cell, property.floatValue);
                if (EditorGUI.EndChangeCheck()) property.floatValue = Mathf.Max(minimum, value);
            }
            else
            {
                double value = EditorGUI.DoubleField(cell, property.doubleValue);
                if (EditorGUI.EndChangeCheck()) property.doubleValue = System.Math.Max(minimum, value);
            }
            EditorGUI.EndProperty();
        }

        private static Rect Cell(Rect row, int index, int count)
        {
            float width = row.width * 0.7f / count;
            return new Rect(row.x + row.width * 0.3f + index * width, row.y, width - 3, row.height);
        }

        private static void DrawPreview(MasterBalance balance)
        {
            Title("Preview");
            string[] headers = { "Bugs / sec", "Health", "Bite", "Coins" };
            Rect row = EditorGUILayout.GetControlRect();
            for (int i = 0; i < headers.Length; i++) EditorGUI.LabelField(Cell(row, i, headers.Length), headers[i], EditorStyles.miniLabel);
            foreach (int stage in PreviewStages)
            {
                row = EditorGUILayout.GetControlRect();
                EditorGUI.LabelField(row, "Stage " + stage);
                string[] values =
                {
                    (balance.GetSpawnRateMultiplier(stage) / balance.startingSpawnInterval).ToString("0.0"),
                    "x" + balance.GetHealthMultiplier(stage).ToString("0.0"),
                    "x" + balance.GetBiteMultiplier(stage).ToString("0.0"),
                    "x" + balance.GetCoinMultiplier(stage).ToString("0.0")
                };
                for (int i = 0; i < values.Length; i++) EditorGUI.LabelField(Cell(row, i, values.Length), values[i]);
            }
        }
    }
}
