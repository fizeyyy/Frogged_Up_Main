using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>How a move goes on after a frame.</summary>
    public enum MoveResult { Running, Done, Tired }

    /// <summary>
    /// A special attack that belongs to one boss. Sits beside the BossBrain, which picks it like its other attacks and hands
    /// over control until it is done. Tired leaves the boss stunned, which is the moment to strike.
    /// </summary>
    public abstract class BossMove : MonoBehaviour
    {
        [Tooltip("Chance in each phase compared with the other attacks. 0 = never. Phases without a number use the last one.")]
        [SerializeField] private float[] weights = { 1 };
        [Tooltip("Distance to the hero at which it can begin.")]
        [SerializeField, Min(0)] private float minimumRange;
        [SerializeField, Min(0)] private float maximumRange = 12f;
        [Tooltip("Seconds between the mark on the ground and the hit.")]
        [SerializeField, Min(0.1f)] protected float warning = 1f;
        [SerializeField, Min(0)] protected float damage = 14f;

        private readonly List<Telegraph> marks = new List<Telegraph>();

        protected BossBrain Brain { get; private set; }
        protected Enemy Self => Brain.Self;
        protected EnemyWorld World => Brain.World;
        protected Vector3 ToHero => Flat(World.Player.Position - Self.Position);

        /// <summary>In the air or under the ground, so the hero can pass.</summary>
        public virtual bool IsAway => false;
        /// <summary>Damage that gets through while the move runs. 1 = all.</summary>
        public virtual float GetDamageFactor(AttackKind kind) => 1;

        public void Initialize(BossBrain brain) => Brain = brain;

        public float GetWeight(int phase, float distance) => weights.Length == 0 || distance < minimumRange || distance > maximumRange ? 0 : At(weights, phase);

        public abstract void Begin(int phase);
        public abstract MoveResult Tick(float deltaTime);
        /// <summary>Runs all the time, for things that stay behind.</summary>
        public virtual void TickLeftovers(float deltaTime) { }
        /// <summary>The fight is over or begins again.</summary>
        public virtual void Clear() => HideMarks();

        protected Telegraph GetMark(int index)
        {
            while (marks.Count <= index) marks.Add(Instantiate(Brain.MarkTemplate, Brain.MarkTemplate.transform.parent));
            return marks[index];
        }

        protected void HideMarks()
        {
            foreach (Telegraph mark in marks) mark.Hide();
        }

        protected static T At<T>(T[] values, int phase) => values[Mathf.Min(phase, values.Length - 1)];

        protected static Vector3 Flat(Vector3 value)
        {
            value.y = 0;
            return value;
        }
    }
}
