using UnityEngine;

namespace FrogGame
{
    /// <summary>Quick scale bump for counters, icons and cards.</summary>
    public class UIPunch : MonoBehaviour
    {
        [SerializeField] private float strength = 0.15f;
        [SerializeField] private float recovery = 7f;

        private float amount;

        public void Punch()
        {
            amount = 1;
            enabled = true;
        }

        private void OnDisable() => transform.localScale = Vector3.one;

        private void Update()
        {
            amount = Mathf.MoveTowards(amount, 0, recovery * Time.unscaledDeltaTime);
            transform.localScale = Vector3.one * (1 + amount * strength);
            if (amount <= 0) enabled = false;
        }
    }
}
