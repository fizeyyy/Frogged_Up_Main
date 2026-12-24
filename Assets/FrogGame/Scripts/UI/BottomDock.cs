using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>
    /// Tab bar with a panel that slides up from the bottom. The pond stays visible and playable above it.
    /// </summary>
    public class BottomDock : MonoBehaviour
    {
        [Serializable]
        private class Tab
        {
            public Button button;
            public RectTransform visual;
            public Image background;
            public GameObject badge;
            public TMP_Text badgeText;
            public DockPage page;
            [NonSerialized] public Color color;
        }

        // 0 buys as many levels as possible.
        private static readonly int[] BuyAmounts = { 1, 10, 100, 0 };

        [SerializeField] private Tab[] tabs;
        [SerializeField] private RectTransform tabBar;

        [Header("Panel")]
        [SerializeField] private RectTransform panel;
        [SerializeField] private Button expandButton;
        [SerializeField] private RectTransform expandArrow;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField] private TMP_Text dpsText;
        [SerializeField] private TMP_Text coinText;
        [SerializeField] private Button buyAmountButton;
        [SerializeField] private TMP_Text buyAmountText;

        [Header("Size (share of the screen height)")]
        [SerializeField, Range(0.2f, 0.8f)] private float normalHeight = 0.42f;
        [SerializeField, Range(0.2f, 0.8f)] private float expandedHeight = 0.62f;
        [SerializeField] private float slideSpeed = 14f;
        [SerializeField] private float raisedTabOffset = 14f;

        private UIContext context;
        private Tab open;
        private bool expanded;
        private int buyIndex;
        private float height, timer;

        public bool IsOpen => open != null;
        /// <summary>Levels bought per press. 0 = as many as possible.</summary>
        public int BuyAmount => BuyAmounts[buyIndex];

        public void Initialize(UIContext uiContext)
        {
            context = uiContext;
            foreach (Tab tab in tabs)
            {
                tab.color = tab.background.color;
                tab.page.Initialize(context, this);
                tab.button.onClick.AddListener(() => Toggle(tab));
            }
            closeButton.onClick.AddListener(Close);
            expandButton.onClick.AddListener(() => expanded = !expanded);
            buyAmountButton.onClick.AddListener(() =>
            {
                buyIndex = (buyIndex + 1) % BuyAmounts.Length;
                Refresh();
            });
            panel.gameObject.SetActive(false);
            UpdateTabs();
            RefreshBadges();
            ApplyHeight();
        }

        /// <summary>The page on show, or null while the dock is closed.</summary>
        public DockPage OpenPage => open?.page;

        /// <summary>The tab button of the first page that matches, or null.</summary>
        public RectTransform FindTabButton(Predicate<DockPage> match)
        {
            foreach (Tab tab in tabs)
                if (match(tab.page)) return (RectTransform)tab.button.transform;
            return null;
        }

        public void OpenFrogs() => OpenWhere(page => page is FrogPage);

        /// <summary>Opens the tab that sells an upgrade of this stat.</summary>
        public void OpenUpgrade(StatType stat)
        {
            foreach (UpgradeData upgrade in context.Database.upgrades)
                if (upgrade != null && upgrade.stat == stat)
                {
                    OpenWhere(page => page is UpgradePage upgrades && upgrades.Tab == upgrade.tab);
                    if (OpenPage is UpgradePage opened) opened.ScrollTo(stat);
                    return;
                }
        }

        private void OpenWhere(Predicate<DockPage> match)
        {
            foreach (Tab tab in tabs)
                if (match(tab.page))
                {
                    Open(tab);
                    return;
                }
        }

        private void Toggle(Tab tab)
        {
            if (open == tab) Close();
            else Open(tab);
        }

        private void Open(Tab tab)
        {
            // Also hides a page that is still sliding out.
            foreach (Tab other in tabs) other.page.gameObject.SetActive(other == tab);
            open = tab;
            panel.gameObject.SetActive(true);
            titleText.text = tab.page.Title;
            buyAmountButton.gameObject.SetActive(tab.page.UsesBuyAmount);
            UpdateTabs();
            Refresh();
        }

        public void Close()
        {
            open = null;
            expanded = false;
            UpdateTabs();
        }

        public void Refresh()
        {
            timer = 0.2f;
            RefreshBadges();
            if (open == null) return;
            subtitleText.text = open.page.Subtitle;
            dpsText.text = $"{NumberFormatter.Format(context.Frogs.TotalDps)} <color=#9FB4BC>Frog DPS</color>";
            coinText.text = NumberFormatter.Format(context.Economy.Coins);
            buyAmountText.text = BuyAmount == 0 ? "BUY MAX" : $"BUY x{BuyAmount}";
            open.page.Refresh();
        }

        private void RefreshBadges()
        {
            foreach (Tab tab in tabs)
            {
                int count = tab.page.CountAffordable();
                tab.badge.SetActive(count > 0);
                if (count > 0) tab.badgeText.text = count.ToString();
            }
        }

        private void UpdateTabs()
        {
            foreach (Tab tab in tabs)
            {
                bool selected = tab == open;
                tab.visual.anchoredPosition = new Vector2(0, selected ? raisedTabOffset : 0);
                Color color = selected || open == null ? tab.color : Color.Lerp(tab.color, Color.black, 0.3f);
                color.a = 1;
                tab.background.color = color;
            }
        }

        private void Update()
        {
            if (context == null) return;
            timer -= Time.unscaledDeltaTime;
            if (timer <= 0) Refresh();

            float full = ((RectTransform)transform).rect.height;
            float target = open == null ? 0 : full * (expanded ? expandedHeight : normalHeight);
            height = Mathf.Lerp(height, target, 1 - Mathf.Exp(-slideSpeed * Time.unscaledDeltaTime));
            if (Mathf.Abs(height - target) < 1) height = target;
            if (open == null && height <= 0 && panel.gameObject.activeSelf) panel.gameObject.SetActive(false);
            expandArrow.localRotation = Quaternion.Euler(0, 0, expanded ? 180 : 0);
            ApplyHeight();
        }

        private void ApplyHeight()
        {
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, height);
            float pixels = transform.lossyScale.y, resting = tabBar.rect.height * pixels;
            // The expanded panel covers the pond rather than squeezing the frogs into the counters.
            float raised = Mathf.Min(height, ((RectTransform)transform).rect.height * normalHeight);
            context.Pond.SetBottomInset(resting + raised * pixels, resting);
        }
    }
}
