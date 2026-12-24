using UnityEngine;

namespace FrogGame
{
    /// <summary>Shows an upgrade on the characters it makes stronger, so the player sees who got better and by how much.</summary>
    public class UpgradeFeedback : MonoBehaviour
    {
        [SerializeField] private ParticleSystem sparkle;
        [SerializeField] private Color textColor = new Color(0.65f, 1f, 0.45f);
        [SerializeField] private Color perkColor = new Color(1f, 0.85f, 0.3f);

        public void Initialize(GameEvents events, VfxManager vfx, FrogManager frogs, MainFrog mainFrog,
            MainFrogUpgrades heroLevels, CombatEffects effects, PondView pond)
        {
            events.OnUpgradePurchased += (upgrade, level) =>
            {
                string text = $"{upgrade.displayName}\n{upgrade.FormatEffect(level)}";
                if (!IsFrogStat(upgrade.stat))
                {
                    mainFrog.Flourish();
                    vfx.Play(sparkle, mainFrog.Center, Color.white);
                    vfx.ShowText(text, textColor, mainFrog.Center + Vector3.up * 1.6f, 1f);
                    return;
                }
                foreach (FrogController frog in frogs.LivingFrogs)
                {
                    if (frog.IsAirborne) continue;
                    frog.Land(1);
                    vfx.Play(sparkle, frog.transform.position, Color.white);
                    vfx.ShowText(upgrade.FormatEffect(level), textColor, frog.transform.position + Vector3.up * 0.7f, 0.9f);
                }
            };
            events.OnMainFrogHealed += () =>
            {
                vfx.Play(sparkle, mainFrog.Center, Color.white);
                vfx.ShowText("FULL HEALTH!", textColor, mainFrog.Center + Vector3.up * 1.6f, 1.2f);
                effects.Ring(mainFrog.Center, 3, textColor);
            };
            events.OnMainFrogUpgraded += level =>
            {
                mainFrog.Flourish();
                vfx.Play(sparkle, mainFrog.Center, Color.white);
                vfx.ShowText($"LEVEL {level}!\n{heroLevels.Current.title}", perkColor, mainFrog.Center + Vector3.up * 1.8f, 1.4f);
                effects.Ring(mainFrog.Center, 6, perkColor);
                pond.Shake(0.7f);
            };
            events.OnPerkUnlocked += (_, __) =>
            {
                effects.Ring(mainFrog.Center, 5, perkColor);
                pond.Shake(0.5f);
            };
        }

        private static bool IsFrogStat(StatType stat) =>
            stat == StatType.FrogDamage || stat == StatType.FrogAttackSpeed || stat == StatType.FrogLifespan || stat == StatType.FrogRange;
    }
}
