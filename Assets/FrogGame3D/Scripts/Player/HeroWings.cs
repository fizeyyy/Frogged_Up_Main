using UnityEngine;

namespace FroggedUp
{
    /// <summary>Slowly beats the wings of the highest ranks. They start at their joint.</summary>
    public class HeroWings : MonoBehaviour
    {
        [SerializeField] private Transform left, right;
        [Tooltip("Largest turn in degrees.")]
        [SerializeField, Range(0, 60)] private float turn = 14f;
        [SerializeField, Min(0)] private float beatsPerSecond = 0.9f;

        private void Update()
        {
            float beat = Mathf.Sin(Time.time * beatsPerSecond * Mathf.PI * 2);
            left.localRotation = Quaternion.Euler(0, turn * beat, -turn * 0.5f * beat);
            right.localRotation = Quaternion.Euler(0, -turn * beat, turn * 0.5f * beat);
        }
    }
}
