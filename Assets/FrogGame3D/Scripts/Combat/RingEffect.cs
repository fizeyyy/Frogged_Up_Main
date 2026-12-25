using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>A flat wave on the ground that shows the exact area of an explosion or spell.</summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class RingEffect : MonoBehaviour
    {
        private static readonly int Progress = Shader.PropertyToID("_Progress"), Tint = Shader.PropertyToID("_Color");

        [SerializeField, Min(0.05f)] private float seconds = 0.4f;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private Action<RingEffect> finished;
        private Color color;
        private float age;

        public void Play(Vector3 position, float radius, Color tint, Action<RingEffect> onFinished)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(90, 0, 0));
            transform.localScale = Vector3.one * (radius * 2);
            color = tint;
            finished = onFinished;
            age = 0;
            Apply();
        }

        private void Update()
        {
            age += Time.deltaTime;
            if (age >= seconds) finished(this);
            else Apply();
        }

        private void Apply()
        {
            block ??= new MaterialPropertyBlock();
            if (meshRenderer == null) meshRenderer = GetComponent<MeshRenderer>();
            block.SetFloat(Progress, age / seconds);
            block.SetColor(Tint, color);
            meshRenderer.SetPropertyBlock(block);
        }
    }
}
