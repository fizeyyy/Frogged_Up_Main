using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Health of the boss with a mark for every phase, and an arrow at the edge of the screen while it is out of sight.</summary>
    public class BossBar : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text title;
        [SerializeField] private Image fill;
        [SerializeField] private Image trail;
        [SerializeField] private RectTransform arrow;
        [Tooltip("Lines on the bar. Placed where the next phases begin.")]
        [SerializeField] private RectTransform[] marks;
        [Tooltip("Distance of the arrow from the edge, as a share of the screen width.")]
        [SerializeField, Range(0, 0.4f)] private float arrowMargin = 0.09f;

        private BossDirector boss;
        private Camera view;

        public void Initialize(BossDirector director, Camera worldCamera)
        {
            boss = director;
            view = worldCamera;
            group.alpha = 0;
            arrow.gameObject.SetActive(false);
            boss.Arrived += enemy =>
            {
                title.text = enemy.Data.displayName.ToUpperInvariant();
                trail.fillAmount = 1;
                PlaceMarks(enemy.Brain as BossBrain);
            };
        }

        public void Tick(float deltaTime)
        {
            bool fighting = boss.Boss != null && !boss.IsDefeated;
            group.alpha = Mathf.MoveTowards(group.alpha, fighting ? 1 : 0, deltaTime * 4);
            float share = boss.HealthShare;
            fill.fillAmount = share;
            trail.fillAmount = Mathf.Max(share, Mathf.MoveTowards(trail.fillAmount, share, deltaTime * 0.4f));
            PointAt(fighting ? boss.Boss : null);
        }

        private void PlaceMarks(BossBrain brain)
        {
            for (int i = 0; i < marks.Length; i++)
            {
                // The first phase begins at full health and needs no mark.
                bool used = brain != null && i + 1 < brain.Phases.Count;
                marks[i].gameObject.SetActive(used);
                if (!used) continue;
                float share = brain.Phases[i + 1].healthShare;
                marks[i].anchorMin = new Vector2(share, 0);
                marks[i].anchorMax = new Vector2(share, 1);
                marks[i].anchoredPosition = Vector2.zero;
            }
        }

        private void PointAt(Enemy target)
        {
            Vector3 place = target != null ? view.WorldToViewportPoint(target.Position + Vector3.up) : Vector3.zero;
            bool hidden = target != null && (place.x < 0 || place.x > 1 || place.y < 0 || place.y > 1);
            if (arrow.gameObject.activeSelf != hidden) arrow.gameObject.SetActive(hidden);
            if (!hidden) return;
            // Not under a notch.
            Vector2 center = Screen.safeArea.center;
            var offset = new Vector2(place.x * Screen.width, place.y * Screen.height) - center;
            Vector2 room = Screen.safeArea.size / 2 - Vector2.one * (Screen.width * arrowMargin);
            float scale = Mathf.Min(room.x / Mathf.Max(0.01f, Mathf.Abs(offset.x)), room.y / Mathf.Max(0.01f, Mathf.Abs(offset.y)));
            arrow.position = center + offset * scale;
            arrow.rotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, offset));
        }
    }
}
