using UnityEngine;

namespace FrogGame
{
    /// <summary>The bubble around an adapted bug. Its colour and icon show which attack breaks it.</summary>
    public class BugBubble : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer shell;
        [SerializeField] private SpriteRenderer icon;

        [SerializeField] private float iconSize = 1.45f;

        private float size, wobble;

        public void Show(Color color, Sprite weakness, float bugSize)
        {
            size = bugSize;
            wobble = 0;
            shell.color = color;
            icon.sprite = weakness;
            // Large bugs need a readable icon, not a huge one.
            icon.transform.localScale = Vector3.one * (iconSize / Mathf.Max(1, bugSize));
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        /// <summary>Shakes the bubble when it absorbs a hit.</summary>
        public void Hit() => wobble = 1;

        private void Update()
        {
            wobble = Mathf.MoveTowards(wobble, 0, Time.deltaTime * 3);
            float wave = Mathf.Sin(Time.time * 4 + transform.position.x) * 0.03f + Mathf.Sin(wobble * 20) * wobble * 0.15f;
            transform.localScale = new Vector3(1 + wave, 1 - wave, 1) * size;
        }
    }
}
