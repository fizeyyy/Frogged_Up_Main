using UnityEngine;

namespace FrogGame
{
    /// <summary>Small world-space progress bar used for bug health and frog lifespan.</summary>
    public class WorldBar : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer fill;
        [SerializeField] private float fillWidth = 1f;
        [SerializeField] private float fillHeight = 0.12f;
        [SerializeField] private Gradient colors;

        public void SetFill(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            // Sliced sprites need a minimum width to keep their rounded ends.
            float width = Mathf.Max(fillHeight, fillWidth * fraction);
            fill.size = new Vector2(width, fillHeight);
            fill.transform.localPosition = new Vector3((width - fillWidth) * 0.5f, 0, 0);
            fill.color = colors.Evaluate(fraction);
        }
    }
}
