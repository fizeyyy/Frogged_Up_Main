using UnityEngine;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>Always shows what the swarm resists, what it is weak to, and how soon it changes again.</summary>
    public class SwarmChip : MonoBehaviour
    {
        [SerializeField] private AttackPalette palette;
        [SerializeField] private Image resisted;
        [SerializeField] private Image weakness;
        [SerializeField] private Image timer;

        private SwarmMemory swarm;

        public void Initialize(SwarmMemory memory)
        {
            swarm = memory;
            swarm.Adapted += () =>
            {
                resisted.sprite = palette.GetIcon(swarm.Resisted);
                weakness.sprite = palette.GetIcon(swarm.Weakness);
                gameObject.SetActive(true);
            };
            swarm.WeaknessChanged += () => weakness.sprite = palette.GetIcon(swarm.Weakness);
            gameObject.SetActive(false);
        }

        public void Tick()
        {
            if (swarm.HasAdapted) timer.fillAmount = swarm.Progress;
        }
    }
}
