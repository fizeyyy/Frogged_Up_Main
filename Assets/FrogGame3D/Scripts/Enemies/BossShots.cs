using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace FroggedUp
{
    /// <summary>
    /// The shots of a boss: a fan along the ground, or shots that fall from the sky. Both are marked on the ground first.
    /// Shots of one attack hurt the hero only once.
    /// </summary>
    public class BossShots : MonoBehaviour
    {
        private const float FlyHeight = 1f, FallHeight = 13f, FallSeconds = 0.4f;

        [Tooltip("Copied for every mark on the ground.")]
        [SerializeField] private Telegraph markTemplate;
        [Tooltip("Copied for every shot. Its tip points along the blue axis.")]
        [SerializeField] private Transform shotTemplate;

        private class Volley
        {
            public bool hasHit;
        }

        private class Shot
        {
            public Volley volley;
            public Transform model;
            /// <summary>Only for falling shots.</summary>
            public Telegraph mark;
            public Vector3 start, direction;
            public float age, seconds, speed, radius, damage;
        }

        private readonly List<Shot> active = new List<Shot>();
        private readonly List<Telegraph> aimMarks = new List<Telegraph>();
        private readonly Stack<Telegraph> freeMarks = new Stack<Telegraph>();
        private readonly Stack<Transform> freeModels = new Stack<Transform>();

        /// <summary>Arguments: damage and push.</summary>
        public Action<float, Vector3> Hit { private get; set; }
        /// <summary>Arguments: where and how large.</summary>
        public Action<Vector3, float> Landed { private get; set; }

        /// <summary>Marks where the next fan will fly. Call every frame until it is fired.</summary>
        public void Aim(Vector3 from, Vector3 forward, int count, float angle, float length, float width, float progress)
        {
            while (aimMarks.Count < count) aimMarks.Add(TakeMark());
            for (int i = 0; i < count; i++) aimMarks[i].ShowStrip(from, Direction(forward, i, count, angle), length, width, progress);
        }

        public void Fire(Vector3 from, Vector3 forward, int count, float angle, float length, float width, float speed, float damage)
        {
            HideAim();
            var volley = new Volley();
            for (int i = 0; i < count; i++)
                active.Add(new Shot
                {
                    volley = volley, model = TakeModel(), start = from, direction = Direction(forward, i, count, angle),
                    seconds = length / speed, speed = speed, radius = width / 2, damage = damage
                });
        }

        /// <summary>The first shot falls on the target, the others around it.</summary>
        public void Drop(Vector3 target, int count, float radius, float spread, float warning, float delay, float damage, Arena arena)
        {
            var volley = new Volley();
            float turn = Random.Range(0, 360f);
            for (int i = 0; i < count; i++)
            {
                // Spread evenly around the target, so there is always a gap to run to.
                Vector3 offset = i == 0 ? Vector3.zero : Quaternion.Euler(0, turn + i * 360f / (count - 1), 0) * Vector3.forward * Random.Range(Mathf.Min(radius * 1.6f, spread), spread);
                active.Add(new Shot
                {
                    volley = volley, model = TakeModel(), mark = TakeMark(), start = arena.Clamp(target + offset, radius),
                    seconds = warning + i * delay, radius = radius, damage = damage
                });
            }
        }

        public void Tick(Vector3 hero, float heroRadius, float deltaTime)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                Shot shot = active[i];
                float before = shot.age;
                shot.age = Mathf.Min(shot.age + deltaTime, shot.seconds);
                if (shot.mark != null) Fall(shot, hero);
                else Fly(shot, before, hero, heroRadius);
                if (shot.age < shot.seconds) continue;
                Release(shot);
                active.RemoveAt(i);
            }
        }

        public void Clear()
        {
            HideAim();
            foreach (Shot shot in active) Release(shot);
            active.Clear();
        }

        private void Fly(Shot shot, float before, Vector3 hero, float heroRadius)
        {
            Place(shot.model, shot.start + shot.direction * (shot.age * shot.speed) + Vector3.up * FlyHeight, shot.direction);
            Vector3 toHero = hero - shot.start;
            toHero.y = 0;
            // Looks at the whole step, so a slow frame cannot jump over the hero.
            float along = Mathf.Clamp(Vector3.Dot(toHero, shot.direction), before * shot.speed, shot.age * shot.speed);
            if ((toHero - shot.direction * along).magnitude <= shot.radius + heroRadius * 0.6f) Hurt(shot, shot.direction * 6);
        }

        private void Fall(Shot shot, Vector3 hero)
        {
            shot.mark.ShowCircle(shot.start, shot.radius, shot.age / shot.seconds);
            float left = shot.seconds - shot.age;
            bool visible = left <= FallSeconds;
            if (shot.model.gameObject.activeSelf != visible) shot.model.gameObject.SetActive(visible);
            if (visible) shot.model.SetPositionAndRotation(shot.start + Vector3.up * (FallHeight * left / FallSeconds), Quaternion.Euler(90, 0, 0));
            if (left > 0) return;
            Landed?.Invoke(shot.start, shot.radius);
            Vector3 toHero = hero - shot.start;
            toHero.y = 0;
            if (toHero.magnitude <= shot.radius) Hurt(shot, toHero.normalized * 6);
        }

        private void Hurt(Shot shot, Vector3 push)
        {
            if (shot.volley.hasHit) return;
            shot.volley.hasHit = true;
            Hit?.Invoke(shot.damage, push);
        }

        private static void Place(Transform model, Vector3 position, Vector3 direction)
        {
            model.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            if (!model.gameObject.activeSelf) model.gameObject.SetActive(true);
        }

        private static Vector3 Direction(Vector3 forward, int index, int count, float angle) =>
            Quaternion.Euler(0, (index - (count - 1) / 2f) * angle, 0) * forward;

        private void HideAim()
        {
            foreach (Telegraph mark in aimMarks) ReleaseMark(mark);
            aimMarks.Clear();
        }

        private Telegraph TakeMark() => freeMarks.Count > 0 ? freeMarks.Pop() : Instantiate(markTemplate, transform);
        private Transform TakeModel() => freeModels.Count > 0 ? freeModels.Pop() : Instantiate(shotTemplate, transform);

        private void ReleaseMark(Telegraph mark)
        {
            mark.Hide();
            freeMarks.Push(mark);
        }

        private void Release(Shot shot)
        {
            if (shot.mark != null) ReleaseMark(shot.mark);
            shot.model.gameObject.SetActive(false);
            freeModels.Push(shot.model);
        }
    }
}
