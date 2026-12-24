using UnityEngine;

namespace FrogGame
{
    /// <summary>Drifts the clouds slowly over the background, in whole pixels like the art. The picture repeats after half its width.</summary>
    public class BackgroundClouds : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer clouds;
        [Tooltip("Art pixels per second.")]
        [SerializeField] private float speed = 2f;

        private float distance, rushSpeed, rushSeconds, rushLeft;

        /// <summary>Races the clouds past for a moment, slowing down again smoothly.</summary>
        public void Rush(float extraSpeed, float seconds)
        {
            rushSpeed = extraSpeed;
            rushSeconds = rushLeft = seconds;
        }

        private void Update()
        {
            rushLeft = Mathf.Max(0, rushLeft - Time.deltaTime);
            float rush = rushLeft > 0 ? rushSpeed * rushLeft / rushSeconds : 0;
            distance += (speed + rush) * Time.deltaTime;
            Sprite sprite = clouds.sprite;
            float period = sprite.rect.width / 2;
            float pixels = Mathf.Floor(distance = Mathf.Repeat(distance, period));
            clouds.transform.localPosition = new Vector3((period / 2 - pixels) / sprite.pixelsPerUnit, 0, 0);
        }
    }
}
