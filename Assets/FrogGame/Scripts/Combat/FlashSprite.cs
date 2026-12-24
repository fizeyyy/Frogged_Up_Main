using System;
using UnityEngine;

namespace FrogGame
{
    /// <summary>A picture that grows and fades within a moment: rings, slashes and lashes.</summary>
    public class FlashSprite : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;

        private Action<FlashSprite> finished;
        private Vector2 startSize, endSize;
        private Color color;
        private float age, duration;

        /// <summary>Sizes are in world units.</summary>
        public void Play(Sprite sprite, Vector3 position, float angle, Vector2 from, Vector2 to, Color tint, float seconds,
            Action<FlashSprite> onFinished)
        {
            body.sprite = sprite;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, angle));
            startSize = from;
            endSize = to;
            color = tint;
            duration = seconds;
            age = 0;
            finished = onFinished;
            Apply(0);
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= duration) finished(this);
            else Apply(age / duration);
        }

        private void Apply(float t)
        {
            Vector2 size = Vector2.Lerp(startSize, endSize, Easing.OutCubic(t));
            Vector3 bounds = body.sprite.bounds.size;
            transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1);
            body.color = new Color(color.r, color.g, color.b, color.a * (1 - t * t));
        }
    }
}
