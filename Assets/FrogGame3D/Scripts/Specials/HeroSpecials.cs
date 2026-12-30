using System;
using System.Collections.Generic;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>The special attacks that fire by themselves. The God Slash is separate, because the player triggers it.</summary>
    public enum SpecialKind { BladeStorm, WarCry, FrogStorm }

    /// <summary>What special attacks work with.</summary>
    public class SpecialContext
    {
        public CombatServices Services { get; }
        public PlayerMotor Player { get; }
        public HeroView View { get; }
        public SwordAttack Sword { get; }
        public HelperSquad Squad { get; }
        public PondBalance Balance { get; }

        public SpecialContext(CombatServices services, PlayerMotor player, HeroView view, SwordAttack sword, HelperSquad squad, PondBalance balance)
        {
            Services = services;
            Player = player;
            View = view;
            Sword = sword;
            Squad = squad;
            Balance = balance;
        }
    }

    /// <summary>Holds the hero's automatic special attacks. Cards unlock and improve them.</summary>
    public class HeroSpecials : MonoBehaviour
    {
        [SerializeField] private List<AutoSpecial> specials = new List<AutoSpecial>();

        public IReadOnlyList<AutoSpecial> All => specials;
        public event Action<AutoSpecial> Fired;

        public void Initialize(SpecialContext context)
        {
            foreach (AutoSpecial special in specials)
            {
                AutoSpecial current = special;
                special.Initialize(context, () => Fired?.Invoke(current));
            }
        }

        public void Upgrade(SpecialKind kind)
        {
            foreach (AutoSpecial special in specials)
                if (special.Kind == kind) special.Upgrade();
        }

        public void Tick(float deltaTime)
        {
            foreach (AutoSpecial special in specials) special.Tick(deltaTime);
        }
    }
}
