using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>The main frog's row at the top of a dock page. Shows the form the player can get next.</summary>
    public class MainFrogCard : MonoBehaviour
    {
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text descriptionText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text effectText;
        [SerializeField] private BuyButton buyButton;
        [SerializeField] private UIPunch punch;

        private UIContext context;
        private BottomDock dock;

        public bool CanBuy => context.HeroLevels.CanUpgrade;

        public void Setup(UIContext uiContext, BottomDock owner)
        {
            context = uiContext;
            dock = owner;
            buyButton.SetIcon(context.HeroLevels.Currency.icon);
            buyButton.Button.onClick.AddListener(Buy);
        }

        private void Buy()
        {
            if (!context.HeroLevels.TryUpgrade()) return;
            punch.Punch();
            dock.Refresh();
        }

        public void Refresh()
        {
            MainFrogUpgrades hero = context.HeroLevels;
            MainFrogLevel next = hero.Next;
            nameText.text = hero.Current.title;
            levelText.text = $"Lv. <color=#6FD0FF>{hero.Level}</color> / {hero.MaximumLevel}";
            effectText.text = $"x{NumberFormatter.Format(hero.Current.damageMultiplier)}";
            icon.sprite = (next ?? hero.Current).Icon;
            icon.color = next == null || hero.IsNextUnlocked ? Color.white : new Color(0.1f, 0.18f, 0.2f, 0.75f);
            descriptionText.text = next == null ? hero.Current.FormatBonus()
                : $"<color=#FFD94D>Lv. {hero.Level + 1}:</color> {next.FormatBonus()}";

            if (next == null) buyButton.ShowMessage("MAX");
            else if (!hero.IsNextUnlocked) buyButton.ShowMessage($"Unlocks at\nstage {next.unlockStage}");
            else buyButton.ShowPrice(next.cost, $"Evolve\n{next.title}", hero.CanUpgrade);
        }
    }
}
