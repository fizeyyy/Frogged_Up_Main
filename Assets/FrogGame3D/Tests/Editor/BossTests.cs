using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace FroggedUp.Tests
{
    /// <summary>Every boss has to feel like a different fight.</summary>
    public class BossTests
    {
        private RunConfig run;

        [SetUp]
        public void SetUp() => run = AssetDatabase.LoadAssetAtPath<RunConfig>("Assets/FrogGame3D/Data/RunConfig.asset");

        [Test]
        public void EveryBossHasMovesOfItsOwn()
        {
            var moves = run.bosses.SelectMany(boss => boss.prefab.GetComponents<BossMove>().Select(move => move.GetType())).ToList();
            CollectionAssert.AllItemsAreUnique(moves);
            foreach (EnemyData boss in run.bosses) Assert.IsNotEmpty(boss.prefab.GetComponents<BossMove>(), boss.name);
        }

        [Test]
        public void EveryPhaseHasAnAttackInReach()
        {
            foreach (EnemyData boss in run.bosses)
            {
                var brain = boss.prefab.GetComponent<BossBrain>();
                Assert.GreaterOrEqual(brain.Phases.Count, 2, boss.name);
                for (int i = 0; i < brain.Phases.Count; i++)
                {
                    BossBrain.Phase phase = brain.Phases[i];
                    float total = phase.chargeWeight + phase.slamWeight + phase.volleyWeight + phase.barrageWeight + boss.prefab.GetComponents<BossMove>().Sum(move => move.GetWeight(i, 4));
                    Assert.Greater(total, 0, $"{boss.name}, phase {i + 1}");
                }
            }
        }

        [Test]
        public void EveryAttackLeavesTimeToDodge()
        {
            foreach (EnemyData boss in run.bosses)
                foreach (BossMove move in boss.prefab.GetComponents<BossMove>())
                    Assert.GreaterOrEqual(new SerializedObject(move).FindProperty("warning").floatValue, 0.4f, $"{boss.name}, {move.GetType().Name}");
        }

        [Test]
        public void TheFirstBossesOfNewPlayersStaySimple()
        {
            foreach (string name in new[] { "LittleCicada", "YoungBeetle" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/FrogGame3D/Prefabs/Enemies/{name}.prefab");
                for (int phase = 0; phase < 3; phase++) Assert.AreEqual(0, prefab.GetComponents<BossMove>().Sum(move => move.GetWeight(phase, 4)), name);
                Assert.AreEqual(1, new SerializedObject(prefab.GetComponent<BossBrain>()).FindProperty("frontDamage").floatValue, name);
            }
        }

        [Test]
        public void StandingBesideTheMarkIsSafe()
        {
            const float width = 3.5f;
            for (float along = 0; along <= 10; along += 0.5f)
            {
                Assert.IsTrue(Telegraph.HitsOnStrip(new Vector3(width / 2 - 0.05f, 0, along), Vector3.forward, 0, 10, width, out _));
                Assert.IsFalse(Telegraph.HitsOnStrip(new Vector3(width / 2 + 0.05f, 0, along), Vector3.forward, 0, 10, width, out _));
            }
            Assert.IsFalse(Telegraph.HitsOnStrip(new Vector3(0, 0, 10 + width / 2 + 0.05f), Vector3.forward, 0, 10, width, out _), "Past the end");
        }

        [Test]
        public void StraightAttacksStopAtTheShore()
        {
            var arena = new GameObject("Arena").AddComponent<Arena>();
            try
            {
                const float margin = 1.75f;
                Assert.AreEqual(5, arena.GetRoom(Vector3.zero, Vector3.forward, margin, 5), 0.001f);
                for (int angle = 0; angle < 360; angle += 15)
                {
                    Vector3 from = Vector3.right * (arena.Radius - margin - 1), direction = Quaternion.Euler(0, angle, 0) * Vector3.forward;
                    Vector3 end = from + direction * arena.GetRoom(from, direction, margin, 13);
                    Assert.Less(Vector3.Distance(end, arena.Clamp(end, margin)), 0.001f, $"Leaves the strip at {angle} degrees");
                }
            }
            finally
            {
                Object.DestroyImmediate(arena.gameObject);
            }
        }

        [Test]
        public void BossesComeBackStronger()
        {
            var balance = ScriptableObject.CreateInstance<PondBalance>();
            int count = run.LevelCount;
            Assert.AreSame(run.GetBoss(1), run.GetBoss(count + 1));
            Assert.AreEqual(0, run.GetRound(count));
            Assert.AreEqual(1, run.GetRound(count + 1));
            Assert.Greater(balance.GetBossHealth(run, count + 1), balance.GetBossHealth(run, count));
            Object.DestroyImmediate(balance);
        }

        [Test]
        public void EverySoundHasAClip()
        {
            foreach (string name in new[] { "PondAudio", "MenuAudio" })
            {
                var library = AssetDatabase.LoadAssetAtPath<FrogGame.AudioLibrary>($"Assets/FrogGame3D/Data/{name}.asset");
                Assert.IsNotNull(library.music, name);
                foreach (FrogGame.SoundId sound in System.Enum.GetValues(typeof(FrogGame.SoundId)))
                {
                    if (sound < FrogGame.SoundId.SwordSwing) continue;
                    var entry = library.sounds.Find(item => item.sound == sound);
                    Assert.IsTrue(entry != null && entry.clips.Length > 0 && entry.clips.All(clip => clip != null), $"{name}: {sound}");
                }
            }
        }
    }
}
