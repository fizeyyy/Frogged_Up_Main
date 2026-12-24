using UnityEngine;

namespace FrogGame
{
    /// <summary>Draws a tongue between the mouth and its tip.</summary>
    public class FrogTongue : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer strip;
        [SerializeField] private SpriteRenderer tip;
        [SerializeField] private float width = 0.2f;

        private Sprite defaultTip;
        private float thickness = 1;
        private Vector3 tipScale;

        public Transform Tip => tip.transform;

        public void Setup(FrogData data)
        {
            if (defaultTip == null)
            {
                defaultTip = tip.sprite;
                tipScale = tip.transform.localScale;
            }
            tip.sprite = data.tongueSprite != null ? data.tongueSprite : defaultTip;
            tip.color = strip.color = data.tongueColor;
            Hide();
        }

        /// <summary>1 = normal. Stronger attacks have thicker tongues.</summary>
        public void SetThickness(float value)
        {
            thickness = value;
            tip.transform.localScale = tipScale * value;
        }

        public void Show(Vector3 tipPosition)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            Vector3 mouth = transform.position;
            Vector3 offset = tipPosition - mouth;
            Quaternion rotation = Quaternion.Euler(0, 0, Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg);
            strip.transform.SetPositionAndRotation(mouth + offset * 0.5f, rotation);
            strip.size = new Vector2(offset.magnitude + width, width * thickness);
            tip.transform.SetPositionAndRotation(tipPosition, rotation);
        }

        public void Hide() => gameObject.SetActive(false);
    }
}
