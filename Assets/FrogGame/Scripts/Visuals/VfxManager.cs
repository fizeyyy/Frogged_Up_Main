using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Particles, floating reward text and camera shake, all driven by game events.</summary>
    public class VfxManager : MonoBehaviour
    {
        [SerializeField] private FloatingText floatingTextPrefab;
        [SerializeField] private ParticleSystem bugSplash;
        [SerializeField] private ParticleSystem tapSparks;
        [SerializeField] private ParticleSystem purchaseSparkle;
        [SerializeField] private ParticleSystem frogDeathPuff;
        [Tooltip("Extra coin texts are skipped when this many are already on screen.")]
        [SerializeField] private int maximumFloatingTexts = 30;

        // Each effect needs only one shared instance, because particles stay where they were emitted.
        private readonly Dictionary<ParticleSystem, ParticleSystem[]> instances = new Dictionary<ParticleSystem, ParticleSystem[]>();
        private ComponentPool<FloatingText> texts;
        private int activeTexts;
        private float nextBlockText, nextBiteText, biteSum;
        // Damage numbers must never crowd out the coins.
        private const int MaximumDamageTexts = 14;

        public void Initialize(GameEvents events, PondView pond)
        {
            texts = new ComponentPool<FloatingText>(floatingTextPrefab, transform, 12);

            events.OnBugTapped += (bug, _) => Play(tapSparks, bug.transform.position, Color.white);
            events.OnBugKilled += info =>
            {
                Play(info.data.deathEffect != null ? info.data.deathEffect : bugSplash, info.position, info.data.deathColor);
                if (info.data.deathShake > 0) pond.Shake(info.data.deathShake);
            };
            events.OnRewardReceived += ShowReward;
            events.OnFrogBatted += frog =>
            {
                Play(tapSparks, frog.transform.position, Color.white);
                pond.Shake(0.15f);
            };
            events.OnFlingHit += (position, combo) =>
            {
                Play(tapSparks, position, Color.white);
                if (combo < 2) return;
                float heat = Mathf.Clamp01((combo - 2) / 10f);
                ShowText($"{combo} HITS!", Color.Lerp(Color.white, new Color(1, 0.45f, 0.1f), heat),
                    position + Vector3.up * 0.9f, 1 + 0.7f * heat);
            };
            events.OnBugHurt += (bug, damage, method) =>
            {
                if (activeTexts >= MaximumDamageTexts) return;
                Color color = method == AttackMethod.Sword ? new Color(0.75f, 0.93f, 1f)
                    : method == AttackMethod.Tongue ? new Color(1f, 0.7f, 0.78f) : new Color(0.75f, 1f, 0.55f);
                ShowText(NumberFormatter.Format(System.Math.Ceiling(damage)), color,
                    bug.transform.position + new Vector3(Random.Range(-0.4f, 0.4f), 0.4f, 0), 0.75f);
            };
            events.OnFrogBitten += (position, damage, main) =>
            {
                Play(tapSparks, position, new Color(1f, 0.25f, 0.2f));
                if (!main) return;
                pond.Shake(0.1f);
                // Many bugs bite at once, so their damage is added up.
                biteSum += damage;
                if (Time.time < nextBiteText) return;
                nextBiteText = Time.time + 0.4f;
                ShowText("-" + NumberFormatter.Format(Mathf.Ceil(biteSum)), new Color(1f, 0.3f, 0.25f),
                    position + new Vector3(Random.Range(-0.6f, 0.6f), 0.5f, 0), 1.1f);
                biteSum = 0;
            };
            events.OnBubbleHit += (bug, weak) =>
            {
                if (weak)
                {
                    Play(purchaseSparkle, bug.transform.position, Color.white);
                    return;
                }
                if (Time.time < nextBlockText) return;
                nextBlockText = Time.time + 0.4f;
                ShowText("BLOCKED", new Color(0.8f, 0.85f, 0.9f), bug.transform.position, 0.8f);
            };
            events.OnFrogPurchased += frog => Play(purchaseSparkle, frog.MouthPosition, Color.white);
            events.OnFrogDied += frog => Play(frogDeathPuff, frog.MouthPosition, Color.white);
            events.OnFrogSwallowed += frog =>
            {
                if (frog.Data.eatEffect != null) Play(frog.Data.eatEffect, frog.MouthPosition, Color.white);
            };
        }

        public void Play(ParticleSystem prefab, Vector3 position, Color tint)
        {
            if (prefab == null) return;
            if (!instances.TryGetValue(prefab, out ParticleSystem[] systems))
            {
                ParticleSystem instance = Instantiate(prefab, transform);
                systems = instance.GetComponentsInChildren<ParticleSystem>();
                foreach (ParticleSystem system in systems)
                {
                    ParticleSystem.MainModule main = system.main;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                }
                instances.Add(prefab, systems);
            }

            systems[0].transform.position = position;
            foreach (ParticleSystem system in systems)
            {
                if (tint != Color.white)
                {
                    ParticleSystem.MainModule main = system.main;
                    main.startColor = tint;
                }
                int count = system.emission.burstCount > 0 ? system.emission.GetBurst(0).maxCount : 10;
                system.Emit(count);
            }
        }

        private void ShowReward(RewardResult result)
        {
            bool special = result.reward != null;
            if (!special && activeTexts >= maximumFloatingTexts) return;

            string text = special && result.reward.kind == RewardKind.TemporaryCoinMultiplier
                ? "x" + NumberFormatter.Format(result.reward.coinMultiplier)
                : "+" + NumberFormatter.Format(result.amount);
            Sprite icon = special ? result.reward.DisplayIcon : result.currency.icon;
            Color color = result.currency != null ? result.currency.color : new Color(1f, 0.6f, 0.95f);
            // Special rewards appear above the coin text of the same bug.
            Vector3 position = result.position + new Vector3(0, special ? 0.75f : 0.2f, 0);

            ShowText(text, color, position, special ? 1.3f : 1f, icon);
        }

        public void ShowText(string text, Color color, Vector3 position, float size, Sprite icon = null)
        {
            activeTexts++;
            texts.Get().Play(text, icon, color, position, size, finished =>
            {
                activeTexts--;
                texts.Release(finished);
            });
        }
    }
}
