using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>A shuriken or flying slash. Goes straight and cuts through a number of bugs.</summary>
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;

        private readonly HashSet<int> hits = new HashSet<int>();
        private Action<Projectile> finished;
        private BugSpawner bugs;
        private PondView pond;
        private FrogController frog;
        private AttackMethod method;
        private Vector2 velocity;
        private double damage;
        private float spin, radius;
        private int left;

        public void Launch(Sprite sprite, float size, float spinSpeed, Vector3 position, Vector2 speed, double hitDamage, int pierce,
            FrogController source, AttackMethod attackMethod, Color color, BugSpawner bugSpawner, PondView pondView,
            Action<Projectile> onFinished)
        {
            body.sprite = sprite;
            body.color = color;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, Mathf.Atan2(speed.y, speed.x) * Mathf.Rad2Deg - 90));
            transform.localScale = Vector3.one * (size / sprite.bounds.size.x);
            radius = size * 0.45f;
            spin = spinSpeed;
            velocity = speed;
            damage = hitDamage;
            left = pierce;
            frog = source;
            method = attackMethod;
            bugs = bugSpawner;
            pond = pondView;
            finished = onFinished;
            hits.Clear();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            // Short steps, so nothing is skipped in a slow frame.
            int steps = Mathf.CeilToInt(velocity.magnitude * dt / 0.4f);
            for (int step = 0; step < steps; step++)
            {
                transform.position += (Vector3)velocity * (dt / steps);
                if (!HitBugs()) continue;
                finished(this);
                return;
            }
            transform.Rotate(0, 0, spin * dt);

            Rect area = pond.PlayArea;
            Vector3 position = transform.position;
            if (position.x < area.xMin - 1 || position.x > area.xMax + 1 || position.y > area.yMax + 1 || position.y < area.yMin) finished(this);
        }

        /// <summary>Returns true when the projectile is used up.</summary>
        private bool HitBugs()
        {
            // Backwards, because killed bugs leave the list.
            for (int i = bugs.ActiveBugs.Count - 1; i >= 0; i--)
            {
                if (i >= bugs.ActiveBugs.Count) continue;
                BugController bug = bugs.ActiveBugs[i];
                if (!bug.CanBeHurtBy(method)) continue;
                float reach = radius + bug.TapRadius * 0.6f;
                if ((bug.transform.position - transform.position).sqrMagnitude > reach * reach || !hits.Add(bug.SpawnId)) continue;
                bug.TakeDamage(damage, frog, method);
                if (--left <= 0) return true;
            }
            return false;
        }
    }
}
