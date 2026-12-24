using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace FrogGame
{
    /// <summary>
    /// One spot on the dock. Frogs stand on it in a stack: a new frog drops from above and lands on the top frog,
    /// and when a frog leaves, the ones above fall down.
    /// </summary>
    public class FrogSlot : MonoBehaviour
    {
        [Tooltip("Soft shadow that marks the spot on the deck.")]
        [FormerlySerializedAs("pad")]
        [SerializeField] private SpriteRenderer marker;
        [SerializeField] private GameObject lockIcon;
        [SerializeField] private GameObject emptyIcon;
        [Tooltip("Where the bottom frog stands.")]
        [SerializeField] private Transform frogAnchor;
        [SerializeField] private Color markerColor = new Color(0.16f, 0.08f, 0.02f, 0.35f);
        [SerializeField] private Color lockedColor = new Color(0.16f, 0.08f, 0.02f, 0.18f);

        [Header("Stacking")]
        [Tooltip("Height of each frog on the stack above the one below it.")]
        [SerializeField] private float stackHeight = 0.95f;
        [Tooltip("How high above its place a new frog starts falling.")]
        [SerializeField] private float dropHeight = 7f;
        [SerializeField] private float gravity = 40f;

        private readonly List<FrogController> stack = new List<FrogController>();
        private readonly List<float> fallSpeeds = new List<float>();

        public int Index { get; private set; }
        public bool IsUnlocked { get; private set; }
        /// <summary>Bottom frog first.</summary>
        public IReadOnlyList<FrogController> Frogs => stack;
        public int Count => stack.Count;
        public Transform FrogAnchor => frogAnchor;

        public void Setup(int index) => Index = index;

        public void SetPosition(Vector3 position) => transform.position = position;

        public void SetUnlocked(bool unlocked)
        {
            IsUnlocked = unlocked;
            Refresh();
        }

        /// <summary>Puts a frog on top of the stack, dropping it in from above unless it should appear in place.</summary>
        public void Push(FrogController frog, bool drop)
        {
            stack.Add(frog);
            fallSpeeds.Add(0);
            frog.transform.SetParent(transform, false);
            frog.transform.localPosition = LocalTarget(stack.Count - 1) + (drop ? Vector3.up * dropHeight : Vector3.zero);
            UpdateSorting();
            Refresh();
        }

        /// <summary>Puts a frog that is already in the air on top of the stack. It falls into place from where it is.</summary>
        public void Catch(FrogController frog, float fallSpeed)
        {
            stack.Add(frog);
            fallSpeeds.Add(fallSpeed);
            frog.transform.SetParent(transform, true);
            Vector3 position = frog.transform.localPosition;
            position.x = frogAnchor.localPosition.x;
            position.y = Mathf.Max(position.y, LocalTarget(stack.Count - 1).y + 0.05f);
            frog.transform.localPosition = position;
            UpdateSorting();
            Refresh();
        }

        public void Remove(FrogController frog)
        {
            int index = stack.IndexOf(frog);
            if (index < 0) return;
            stack.RemoveAt(index);
            fallSpeeds.RemoveAt(index);
            UpdateSorting();
            Refresh();
        }

        private Vector3 LocalTarget(int level) => frogAnchor.localPosition + Vector3.up * (level * stackHeight);

        private void Update()
        {
            for (int i = 0; i < stack.Count; i++)
            {
                Transform frog = stack[i].transform;
                Vector3 target = LocalTarget(i), position = frog.localPosition;
                if (position.y <= target.y + 0.001f)
                {
                    frog.localPosition = target;
                    continue;
                }
                fallSpeeds[i] += gravity * Time.deltaTime;
                position.y -= fallSpeeds[i] * Time.deltaTime;
                if (position.y <= target.y)
                {
                    position = target;
                    // A hard landing squashes the frog; a short drop barely does.
                    stack[i].Land(Mathf.Clamp01(fallSpeeds[i] / 20f));
                    fallSpeeds[i] = 0;
                }
                frog.localPosition = position;
            }
        }

        /// <summary>Frogs higher on the stack are drawn over the ones they stand on.</summary>
        private void UpdateSorting()
        {
            for (int i = 0; i < stack.Count; i++) stack[i].SetSortingOrder(13 + Mathf.Min(i, 2));
        }

        private void Refresh()
        {
            marker.color = IsUnlocked ? markerColor : lockedColor;
            lockIcon.SetActive(!IsUnlocked);
            emptyIcon.SetActive(IsUnlocked && stack.Count == 0);
        }
    }
}
