using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>The energy bar and the main frog's special attacks. Sits on the dock's front edge, above the shop panel.</summary>
    public class PowerBar : MonoBehaviour
    {
        [Serializable]
        private class Entry
        {
            public HeroPower power;
            public Button button;
            public Image background;
            [Tooltip("Rises with the energy until the attack is ready.")]
            public Image charge;
            public TMP_Text costText;
            public UIPunch punch;
            [Tooltip("Darkened while the attack is locked.")]
            public Image icon;
            [NonSerialized] public bool ready;
            [NonSerialized] public Color color;
            [NonSerialized] public int shownNumber;
            [NonSerialized] public string shownFormat;
        }

        [SerializeField] private Entry[] entries;
        [SerializeField] private Image energyFill;
        [SerializeField] private Color notReady = new Color(0.25f, 0.3f, 0.34f, 0.95f);

        private UIContext context;
        private RectTransform root;

        /// <summary>The first attack that is ready, for the tutorial's arrow.</summary>
        public RectTransform FindReady()
        {
            foreach (Entry entry in entries)
                if (entry.ready) return (RectTransform)entry.button.transform;
            return null;
        }

        public void Initialize(UIContext uiContext)
        {
            context = uiContext;
            root = (RectTransform)transform;
            foreach (Entry entry in entries)
            {
                entry.color = entry.background.color;
                entry.button.onClick.AddListener(() =>
                {
                    if (context.Powers.TryUse(entry.power)) entry.punch.Punch();
                });
            }
        }

        /// <summary>Only writes text that changed, because this runs every frame.</summary>
        private static void SetText(Entry entry, int number, string format)
        {
            if (entry.shownNumber == number && entry.shownFormat == format) return;
            entry.shownNumber = number;
            entry.shownFormat = format;
            entry.costText.text = string.Format(format, number);
        }

        private void ShowGodTime(Entry entry)
        {
            int seconds = Mathf.CeilToInt(context.Powers.GodSecondsLeft);
            SetText(entry, seconds > 0 ? seconds : 0, seconds > 0 ? "{0}s" : "READY!");
        }

        private void LateUpdate()
        {
            if (context == null) return;
            // Overlay canvas: world positions are screen pixels. Follows the shop panel as it slides.
            Vector3 position = root.position;
            position.y = context.Pond.WorldToScreen(new Vector3(0, context.Pond.PlayArea.yMin, 0)).y;
            root.position = position;

            float energy = context.Powers.Energy;
            energyFill.fillAmount = energy / HeroPowers.MaximumEnergy;
            foreach (Entry entry in entries)
            {
                bool ready = context.Powers.CanUse(entry.power);
                if (ready && !entry.ready) entry.punch.Punch();
                entry.ready = ready;
                entry.button.interactable = ready;
                entry.background.color = ready ? entry.color : notReady;
                bool unlocked = context.Powers.IsUnlocked(entry.power);
                entry.icon.color = unlocked ? Color.white : new Color(0.1f, 0.14f, 0.16f, 0.8f);
                entry.charge.fillAmount = ready || !unlocked ? 0 : context.Powers.GetCharge(entry.power);
                if (!unlocked) SetText(entry, context.Powers.GetUnlockStage(entry.power), "Stage {0}");
                else if (entry.power == HeroPower.GodSlash) ShowGodTime(entry);
                else SetText(entry, Mathf.CeilToInt(context.Powers.GetCost(entry.power)), "{0}");
            }
        }
    }
}
