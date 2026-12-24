using System;
using TMPro;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Rising "+12" label.</summary>
    public class FloatingText : MonoBehaviour
    {
        [SerializeField] private TextMeshPro label;
        [SerializeField] private SpriteRenderer icon;
        [SerializeField] private float duration = 0.9f;
        [SerializeField] private float rise = 1.3f;

        private Action<FloatingText> finished;
        private Vector3 start;
        private Color color;
        private float age, size;

        public void Play(string text, Sprite sprite, Color textColor, Vector3 position, float scale, Action<FloatingText> onFinished)
        {
            label.text = text;
            icon.sprite = sprite;
            color = textColor;
            start = position;
            size = scale;
            age = 0;
            finished = onFinished;
            Apply(0);
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= duration) finished?.Invoke(this);
            else Apply(age / duration);
        }

        private void Apply(float t)
        {
            transform.position = start + new Vector3(0, rise * Easing.OutCubic(t), 0);
            transform.localScale = Vector3.one * (size * Easing.OutBack(Mathf.Clamp01(t * 5 + 0.2f)));
            float alpha = Mathf.Clamp01((1 - t) * 3);
            label.color = new Color(color.r, color.g, color.b, alpha);
            icon.color = new Color(1, 1, 1, alpha);
        }
    }
}
