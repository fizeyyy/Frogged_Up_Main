using UnityEngine;

namespace FroggedUp
{
    /// <summary>Colours a character: a short flash when it is hit, and a lasting tint for states such as frozen.</summary>
    [System.Serializable]
    public class RendererFlash
    {
        private static readonly int FlashColor = Shader.PropertyToID("_FlashColor"), TintColor = Shader.PropertyToID("_StateColor"),
            FlapScale = Shader.PropertyToID("_FlapScale");
        private static MaterialPropertyBlock block;

        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Color color = Color.white;
        [SerializeField, Min(0.01f)] private float seconds = 0.14f;

        private float left;
        private Color tint;
        private bool still;

        public void Play()
        {
            left = seconds;
            Apply();
        }

        /// <param name="stateTint">Alpha is the strength. Clear removes the tint.</param>
        /// <param name="holdStill">Stops the wings.</param>
        public void SetState(Color stateTint, bool holdStill)
        {
            if (stateTint == tint && holdStill == still) return;
            tint = stateTint;
            still = holdStill;
            Apply();
        }

        public void Clear()
        {
            left = 0;
            tint = Color.clear;
            still = false;
            Apply();
        }

        public void Tick(float deltaTime)
        {
            if (left <= 0) return;
            left -= deltaTime;
            Apply();
        }

        private void Apply()
        {
            // Without a block the renderer goes back into the cheap shared batch.
            bool needed = left > 0 || tint.a > 0 || still;
            if (needed)
            {
                block ??= new MaterialPropertyBlock();
                block.SetColor(FlashColor, new Color(color.r, color.g, color.b, Mathf.Clamp01(left / seconds) * 0.85f));
                block.SetColor(TintColor, tint);
                block.SetFloat(FlapScale, still ? 0 : 1);
            }
            foreach (Renderer item in renderers) item.SetPropertyBlock(needed ? block : null);
        }
    }
}
