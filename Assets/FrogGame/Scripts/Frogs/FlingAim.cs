using UnityEngine;

namespace FrogGame
{
    /// <summary>Dotted line that shows where a flung frog will go, bounces included.</summary>
    public class FlingAim : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer dotPrefab;
        [SerializeField, Min(2)] private int dots = 26;
        [Tooltip("Seconds of flight between two dots.")]
        [SerializeField, Min(0.01f)] private float spacing = 0.055f;

        private SpriteRenderer[] line;

        public void Show(Vector2 start, Vector2 direction, Rect area)
        {
            if (line == null) Create();
            Vector2 position = start, velocity = direction * FrogFlight.LaunchSpeed(area);
            const int substeps = 4;
            // The dots run along the line, which shows the direction.
            float offset = Time.unscaledTime * 6 % 1;
            for (int s = 0; s < (int)(offset * substeps); s++) FrogFlight.Step(ref position, ref velocity, area, spacing / substeps);
            for (int i = 0; i < line.Length; i++)
            {
                for (int s = 0; s < substeps; s++) FrogFlight.Step(ref position, ref velocity, area, spacing / substeps);
                float t = (float)i / line.Length;
                line[i].transform.position = position;
                line[i].transform.localScale = dotPrefab.transform.localScale * Mathf.Lerp(1f, 0.45f, t);
                line[i].color = new Color(1, 1, 1, 1 - t * 0.8f);
                line[i].enabled = true;
            }
        }

        public void Hide()
        {
            if (line == null) return;
            foreach (SpriteRenderer dot in line) dot.enabled = false;
        }

        private void Create()
        {
            line = new SpriteRenderer[dots];
            for (int i = 0; i < dots; i++)
            {
                line[i] = Instantiate(dotPrefab, transform);
                line[i].gameObject.SetActive(true);
            }
        }
    }
}
