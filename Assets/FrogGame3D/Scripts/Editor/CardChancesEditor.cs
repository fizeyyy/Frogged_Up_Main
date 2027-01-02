using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FroggedUp.EditorTools
{
    /// <summary>Shows what the dials do: how many level-ups offer at least one card of each group.</summary>
    [CustomEditor(typeof(CardChances))]
    public class CardChancesEditor : Editor
    {
        private const int Runs = 400, Choices = 3;
        private static readonly int[] PreviewLevels = { 3, 8, 15 };

        private CardLibrary library;
        private Dictionary<string, float[]> odds;

        private static readonly (string name, Func<RunCard, int, bool> matches)[] Groups =
        {
            ("New frog", (card, level) => card is HelperCard && level == 0),
            ("One more of a frog", (card, level) => card is HelperCard && level > 0),
            ("Upgrade for one frog", (card, _) => card is StatCard stat && stat.trains.Count > 0),
            ("Upgrade for all frogs", (card, _) => card.category == CardCategory.Frog && card is not HelperCard),
            ("Hero upgrade", (card, _) => card.category == CardCategory.Player && card is not HealCard),
            ("Health", (card, _) => card is HealCard),
            ("Upgrade for all attacks", (card, _) => card.category == CardCategory.Combat && card is StatCard stat && stat.trains.Count == 0),
            ("Special attack", (card, _) => card.category == CardCategory.Special)
        };

        private void OnEnable() => library = AssetDatabase.FindAssets("t:CardLibrary")
            .Select(guid => AssetDatabase.LoadAssetAtPath<CardLibrary>(AssetDatabase.GUIDToAssetPath(guid))).FirstOrDefault(item => item.chances == target);

        public override void OnInspectorGUI()
        {
            EditorGUI.BeginChangeCheck();
            DrawDefaultInspector();
            if (EditorGUI.EndChangeCheck()) odds = null;
            EditorGUILayout.Space(10);
            if (library == null)
            {
                EditorGUILayout.HelpBox("No Card Library uses these chances.", MessageType.Warning);
                return;
            }
            EditorGUILayout.LabelField("Level-ups that offer at least one", EditorStyles.boldLabel);
            odds ??= Measure(library, PreviewLevels, Runs);
            DrawRow("", PreviewLevels.Select(level => $"Level {level}"));
            foreach ((string name, _) in Groups) DrawRow(name, odds[name].Select(share => $"{share * 100:0}%"));
            EditorGUILayout.HelpBox("Simulated with Common (leader), Speed and Rage Frog and Spin Cut equipped, one frog of each card at a time, and random choices. Values vary by a few percent.", MessageType.None);
            if (GUILayout.Button("Measure again")) odds = null;
        }

        private static void DrawRow(string name, IEnumerable<string> values)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(name, GUILayout.Width(170));
            foreach (string value in values) EditorGUILayout.LabelField(value, GUILayout.Width(65));
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>Plays many runs of level-ups. Returns for every group the share of offers that contain it, one value for each level.</summary>
        public static Dictionary<string, float[]> Measure(CardLibrary library, int[] levels, int runs)
        {
            string[] equipped = { "Common Frog", "Speed Frog", "Rage Frog", "Spin Cut" };
            var result = Groups.ToDictionary(group => group.name, _ => new float[levels.Length]);
            RunCard leader = library.cards.First(card => card.title == equipped[0]);
            var offer = new List<RunCard>();
            Random.State state = Random.state;
            Random.InitState(1);
            for (int run = 0; run < runs; run++)
            {
                var deck = new CardDeck(library, card => card is not HelperCard && !(card is SpecialCard) || equipped.Contains(card.title));
                deck.Count(leader);
                var guests = new Queue<HelperCard>();
                for (int level = 2; level <= levels.Max(); level++)
                {
                    deck.Deal(level, Choices, offer);
                    int column = Array.IndexOf(levels, level);
                    if (column >= 0)
                        foreach ((string name, Func<RunCard, int, bool> matches) in Groups)
                            if (offer.Any(card => matches(card, deck.GetLevel(card)))) result[name][column] += 1f / runs;
                    RunCard choice = offer[Random.Range(0, offer.Count)];
                    deck.Count(choice);
                    if (choice is not HelperCard frog) continue;
                    // About as long as a frog stays in a battle.
                    guests.Enqueue(frog);
                    if (guests.Count > 1) deck.Return(guests.Dequeue().frog);
                }
            }
            Random.state = state;
            return result;
        }
    }
}
