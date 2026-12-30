using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Icons of the unlocked automatic specials. The dark part shrinks while they recharge.</summary>
    public class SpecialsBar : MonoBehaviour
    {
        [Serializable]
        private class Slot
        {
            public GameObject root;
            public Image icon;
            public Image shade;
        }

        [SerializeField] private List<Slot> slots = new List<Slot>();

        private HeroSpecials specials;

        public void Initialize(HeroSpecials heroSpecials)
        {
            specials = heroSpecials;
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].icon.sprite = specials.All[i].Icon;
                slots[i].root.SetActive(false);
            }
        }

        /// <summary>The slot of a special attack.</summary>
        public RectTransform GetPlace(AutoSpecial special)
        {
            for (int i = 0; i < slots.Count; i++)
                if (specials.All[i] == special) return (RectTransform)slots[i].root.transform;
            return (RectTransform)transform;
        }

        public void Tick()
        {
            for (int i = 0; i < slots.Count; i++)
            {
                AutoSpecial special = specials.All[i];
                if (special.Level == 0) continue;
                if (!slots[i].root.activeSelf) slots[i].root.SetActive(true);
                slots[i].shade.fillAmount = 1 - special.Charge;
            }
        }
    }
}
