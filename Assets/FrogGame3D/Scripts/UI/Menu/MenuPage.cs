using System;
using FrogGame;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Base of the pages that slide in over the menu.</summary>
    public abstract class MenuPage : MonoBehaviour
    {
        private const float Seconds = 0.25f, Slide = 260f;

        [Header("Page")]
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button close;
        [Tooltip("Brings the main frog into view above the page.")]
        [SerializeField] private bool showsHero;

        private float age, rest;

        protected MenuContext Context { get; private set; }
        protected PlayerAccount Account => Context.Account;
        public bool IsOpen => gameObject.activeSelf;
        public bool ShowsHero => showsHero;
        /// <summary>The player wants to leave.</summary>
        public event Action Closed;

        public void Initialize(MenuContext context)
        {
            Context = context;
            rest = panel.anchoredPosition.y;
            close.onClick.AddListener(() => Closed?.Invoke());
            OnInitialize();
            Account.Changed += () => { if (IsOpen) Refresh(); };
            gameObject.SetActive(false);
        }

        public void Open()
        {
            age = 0;
            gameObject.SetActive(true);
            Animate();
            OnOpen();
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            OnClose();
            gameObject.SetActive(false);
        }

        protected abstract void OnInitialize();
        protected virtual void OnOpen() { }
        protected virtual void OnClose() { }
        /// <summary>Shows the current state. Called whenever the account changes.</summary>
        protected abstract void Refresh();

        protected virtual void Update()
        {
            if (age >= Seconds) return;
            age += Time.unscaledDeltaTime;
            Animate();
        }

        private void Animate()
        {
            float t = Easing.OutCubic(Mathf.Clamp01(age / Seconds));
            group.alpha = t;
            panel.anchoredPosition = new Vector2(panel.anchoredPosition.x, rest - (1 - t) * Slide);
        }
    }
}
