using System;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>The first level unlocks a special attack, every further level improves it.</summary>
    [CreateAssetMenu(menuName = "Frogged Up 3D/Cards/Special Card", fileName = "New Special Card")]
    public class SpecialCard : RunCard
    {
        [Header("Effect")]
        public SpecialKind special;
        [TextArea] public string unlockText;
        [TextArea] public string upgradeText;
        [SerializeField, Min(1)] private int maximumLevel = 5;

        public override int MaximumLevel => maximumLevel;
        public override string Describe(int nextLevel, Predicate<RunCard> isOwned) => nextLevel <= 1 ? unlockText : upgradeText;
        public override void Apply(CardContext context) => context.Specials.Upgrade(special);
    }
}
