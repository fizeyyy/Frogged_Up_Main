using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>Throws webs that stay on the ground for a while and slow the hero down.</summary>
    public class WebMove : BossMove
    {
        [Tooltip("Copied for every web. One unit wide.")]
        [SerializeField] private Transform webTemplate;
        [Tooltip("Webs in each phase.")]
        [SerializeField] private int[] counts = { 2, 3, 4 };
        [SerializeField, Min(0.5f)] private float radius = 2.3f;
        [Tooltip("Webs land up to this far from the hero. The first one always aims at the hero.")]
        [SerializeField, Min(0)] private float spread = 4.5f;
        [SerializeField, Min(0.5f)] private float seconds = 6f;
        [Tooltip("Speed of the hero on a web.")]
        [SerializeField, Range(0.1f, 1)] private float slowdown = 0.45f;

        private class Web
        {
            public Transform model;
            public Vector3 place;
            public Quaternion turn;
            public float left;
        }

        private readonly List<Web> webs = new List<Web>();
        private readonly Stack<Transform> free = new Stack<Transform>();
        private readonly List<Vector3> targets = new List<Vector3>();
        private float age;

        public override void Begin(int phase)
        {
            age = 0;
            targets.Clear();
            int count = At(counts, phase);
            float turn = Random.Range(0, 360f);
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = i == 0 ? Vector3.zero : Quaternion.Euler(0, turn + i * 360f / (count - 1), 0) * Vector3.forward * spread;
                targets.Add(World.Arena.Clamp(World.Player.Position + offset, radius));
            }
        }

        public override MoveResult Tick(float deltaTime)
        {
            age += deltaTime;
            Self.Tilt = -14 * Mathf.Clamp01(age / warning * 2);
            Brain.Turn(ToHero, deltaTime);
            for (int i = 0; i < targets.Count; i++) GetMark(i).ShowCircle(targets[i], radius, age / warning);
            if (age < warning) return MoveResult.Running;
            HideMarks();
            foreach (Vector3 target in targets)
            {
                Drop(target);
                if (Flat(World.Player.Position - target).magnitude <= radius) Brain.Hit(damage, Vector3.zero);
            }
            Brain.Report(BossAction.Web, targets[0], radius);
            return MoveResult.Done;
        }

        /// <summary>Leaves a web without a warning.</summary>
        public void Drop(Vector3 place)
        {
            Transform model = free.Count > 0 ? free.Pop() : Instantiate(webTemplate, webTemplate.parent);
            // Between the lily pads and the marks of the next attack.
            place.y = 0.14f;
            webs.Add(new Web { model = model, place = place, turn = Quaternion.Euler(0, Random.Range(0, 360f), 0), left = seconds });
            model.localScale = Vector3.zero;
            model.gameObject.SetActive(true);
        }

        public override void TickLeftovers(float deltaTime)
        {
            for (int i = webs.Count - 1; i >= 0; i--)
            {
                Web web = webs[i];
                web.left -= deltaTime;
                float size = Mathf.Min(Mathf.Clamp01((seconds - web.left) / 0.2f), Mathf.Clamp01(web.left / 0.4f));
                // It hangs on the boss, which walks away.
                web.model.SetPositionAndRotation(web.place, web.turn);
                web.model.localScale = new Vector3(radius * 2 * size, 1, radius * 2 * size);
                if (Flat(World.Player.Position - web.place).magnitude <= radius) World.Player.Slow(slowdown);
                if (web.left > 0) continue;
                Release(web);
                webs.RemoveAt(i);
            }
        }

        public override void Clear()
        {
            base.Clear();
            foreach (Web web in webs) Release(web);
            webs.Clear();
        }

        private void Release(Web web)
        {
            web.model.gameObject.SetActive(false);
            free.Push(web.model);
        }
    }
}
