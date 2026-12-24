using System;
using System.Collections.Generic;
using UnityEngine;

namespace FrogGame
{
    /// <summary>Coins that fly from killed bugs to the coin counter.</summary>
    public class CoinFlyers : MonoBehaviour
    {
        private class Flyer
        {
            public RectTransform rect;
            public Vector3 from, bend;
            public float time;
        }

        [SerializeField] private RectTransform coinPrefab;
        [SerializeField] private RectTransform target;
        [SerializeField] private float duration = 0.6f;
        [SerializeField] private int maximum = 14;

        private readonly List<Flyer> flyers = new List<Flyer>();
        private ComponentPool<RectTransform> pool;

        public event Action Arrived;

        public void Initialize(GameEvents events, PondView pond, CurrencyData coins)
        {
            pool = new ComponentPool<RectTransform>(coinPrefab, transform, maximum);
            events.OnRewardReceived += result =>
            {
                if (result.currency == coins) Launch(pond.WorldToScreen(result.position));
            };
        }

        private void Launch(Vector2 screenPosition)
        {
            if (flyers.Count >= maximum)
            {
                Arrived?.Invoke();
                return;
            }
            // The canvas is a screen overlay, so screen positions are canvas positions.
            Vector3 from = screenPosition;
            Vector3 side = Vector3.right * (UnityEngine.Random.Range(-0.18f, 0.18f) * Screen.width);
            var flyer = new Flyer { rect = pool.Get(), from = from, bend = (from + target.position) * 0.5f + side };
            flyer.rect.position = from;
            flyers.Add(flyer);
        }

        private void Update()
        {
            for (int i = flyers.Count - 1; i >= 0; i--)
            {
                Flyer flyer = flyers[i];
                flyer.time += Time.unscaledDeltaTime / duration;
                if (flyer.time >= 1)
                {
                    pool.Release(flyer.rect);
                    flyers.RemoveAt(i);
                    Arrived?.Invoke();
                    continue;
                }
                float t = flyer.time * flyer.time;
                flyer.rect.position = Vector3.Lerp(Vector3.Lerp(flyer.from, flyer.bend, t), Vector3.Lerp(flyer.bend, target.position, t), t);
                flyer.rect.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.1f, Mathf.Sin(flyer.time * Mathf.PI));
            }
        }
    }
}
