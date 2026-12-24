using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Base for every window: open and close animation, backdrop and close button.</summary>
    public abstract class PopupWindow : MonoBehaviour
    {
        private const float Duration = 0.22f;

        [Header("Window")]
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button closeButton;
        [Tooltip("Optional. Tapping outside the panel closes the window.")]
        [SerializeField] private Button backdrop;

        protected UIContext Context { get; private set; }
        public bool IsOpen { get; private set; }

        public void Initialize(UIContext context)
        {
            Context = context;
            if (closeButton != null) closeButton.onClick.AddListener(Close);
            if (backdrop != null) backdrop.onClick.AddListener(Close);
            OnInitialize();
            gameObject.SetActive(false);
        }

        protected virtual void OnInitialize() { }

        public virtual void Open()
        {
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            group.blocksRaycasts = true;
            if (!IsOpen) Animate(true);
            IsOpen = true;
        }

        public virtual void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            group.blocksRaycasts = false;
            Animate(false);
        }

        private void Animate(bool opening)
        {
            StopAllCoroutines();
            StartCoroutine(AnimateRoutine(opening));
        }

        private IEnumerator AnimateRoutine(bool opening)
        {
            for (float time = 0; time < Duration; time += Time.unscaledDeltaTime)
            {
                float t = time / Duration;
                group.alpha = opening ? Mathf.Clamp01(t * 2) : 1 - t;
                panel.localScale = Vector3.one * (opening ? Mathf.LerpUnclamped(0.7f, 1, Easing.OutBack(t)) : 1 - 0.15f * t);
                yield return null;
            }
            group.alpha = opening ? 1 : 0;
            panel.localScale = Vector3.one;
            if (!opening) gameObject.SetActive(false);
        }
    }
}
