using System;
using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>All helper frogs of this run and their places around the hero.</summary>
    public class HelperSquad : MonoBehaviour
    {
        [Header("Formation (rings around the hero)")]
        [SerializeField, Min(1)] private int innerPlaces = 5;
        [SerializeField, Min(0.5f)] private float innerRadius = 2.1f;
        [SerializeField, Min(0.5f)] private float outerRadius = 3.4f;
        [Tooltip("Seconds of the hero's movement the frogs jump ahead, so they do not trail behind.")]
        [SerializeField, Min(0)] private float lead = 0.3f;

        [Header("Frogs that stay for a while")]
        [Tooltip("Copied for every frog with a time limit.")]
        [SerializeField] private FrogTimer timerPrefab;

        private readonly List<HelperFrog> frogs = new List<HelperFrog>();
        /// <summary>On their way out. They no longer count.</summary>
        private readonly List<HelperFrog> leaving = new List<HelperFrog>();
        private CombatServices services;
        private PlayerMotor player;
        private Arena arena;

        public IReadOnlyList<HelperFrog> Frogs => frogs;
        /// <summary>Attack speed of all frogs for a while. 1 = normal.</summary>
        public float AttackBoost { get; set; } = 1;
        /// <summary>A frog joined.</summary>
        public event Action<HelperFrog> Joined;
        /// <summary>The time of a frog is over. It is no longer part of the squad.</summary>
        public event Action<HelperFrog> Left;

        /// <summary>Levels of the frogs. Null = all stay as they are.</summary>
        public FrogTraining Training { get; private set; }

        public void UseTraining(FrogTraining training)
        {
            Training = training;
            training.LeveledUp += data =>
            {
                foreach (HelperFrog frog in frogs)
                    if (frog.Data == data) frog.SetLevel(training.GetLevel(data), training.GetDamageFactor(data), training.ExtraStay);
            };
        }

        public void Initialize(CombatServices combat, PlayerMotor hero, Arena pond)
        {
            services = combat;
            player = hero;
            arena = pond;
        }

        public int Count(HelperFrogData data)
        {
            int count = 0;
            foreach (HelperFrog frog in frogs)
                if (frog.Data == data) count++;
            return count;
        }

        public bool CanAdd(HelperFrogData data) => Count(data) < data.maximumCount;

        /// <summary>The first frog of a kind unlocks it; further ones strengthen it. Returns false at the maximum.</summary>
        /// <param name="staysForever">Otherwise it leaves after the time in its data.</param>
        public bool Add(HelperFrogData data, bool staysForever)
        {
            if (!CanAdd(data)) return false;
            HelperFrog frog = Instantiate(data.prefab, transform);
            frogs.Add(frog);
            frog.Initialize(data, services, arena, arena.Clamp(GetPlace(frogs.Count - 1), 0.5f));
            float stay = Training != null ? Training.GetStay(data) : data.staySeconds;
            if (!staysForever && stay > 0) frog.LimitStay(stay, Instantiate(timerPrefab, transform));
            if (Training != null) frog.SetLevel(Training.GetLevel(data), Training.GetDamageFactor(data), 0);
            Joined?.Invoke(frog);
            return true;
        }

        /// <param name="mayAttack">When false, frogs only finish what they have started.</param>
        public void Tick(float deltaTime, bool mayAttack)
        {
            for (int i = 0; i < frogs.Count; i++) frogs[i].Tick(arena.Clamp(GetPlace(i), 0.5f), deltaTime, mayAttack ? AttackBoost : 0);
            for (int i = frogs.Count - 1; i >= 0; i--)
            {
                HelperFrog frog = frogs[i];
                if (!frog.IsTimeOver) continue;
                frogs.RemoveAt(i);
                leaving.Add(frog);
                Left?.Invoke(frog);
            }
            for (int i = leaving.Count - 1; i >= 0; i--)
            {
                if (!leaving[i].TickLeaving(deltaTime)) continue;
                // Its last bombs still land, because they only need its values.
                Destroy(leaving[i].gameObject);
                leaving.RemoveAt(i);
            }
        }

        /// <summary>Evenly spread, starting behind the hero. The outer ring fills up once the inner one is full.</summary>
        private Vector3 GetPlace(int index)
        {
            bool inner = index < innerPlaces;
            int places = inner ? Mathf.Min(innerPlaces, frogs.Count) : frogs.Count - innerPlaces;
            float angle = 180 + (inner ? index : index - innerPlaces) * 360f / Mathf.Max(1, places) + (places == 2 ? 90 : 0) + (inner ? 0 : 18);
            Vector3 offset = Quaternion.Euler(0, angle, 0) * Vector3.forward * (inner ? innerRadius : outerRadius);
            return player.Position + player.Velocity * lead + offset;
        }
    }
}
