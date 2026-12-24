using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FrogGame
{
    /// <summary>Name and health of the boss on screen, if there is one.</summary>
    public class BossBar : MonoBehaviour
    {
        [SerializeField] private GameObject content;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private Image fill;

        private BugSpawner spawner;

        public void Initialize(UIContext context)
        {
            spawner = context.Bugs;
            content.SetActive(false);
        }

        private void Update()
        {
            if (spawner == null) return;
            BugController boss = null;
            // A giant comes first, because it ends the game; otherwise the one furthest down is the most urgent.
            foreach (BugController bug in spawner.ActiveBugs)
            {
                if (!bug.Data.showBossBar) continue;
                if (boss == null || (bug.Data.isGiant && !boss.Data.isGiant)
                    || (bug.Data.isGiant == boss.Data.isGiant && bug.transform.position.y < boss.transform.position.y))
                    boss = bug;
            }

            if (content.activeSelf != (boss != null)) content.SetActive(boss != null);
            if (boss == null) return;
            nameText.text = boss.Data.ignoredByFrogs ? $"{boss.Data.displayName}: <color=#FFE066>TAP IT!</color>" : boss.Data.displayName;
            healthText.text = NumberFormatter.Format(System.Math.Ceiling(boss.Health)) + " HP";
            fill.fillAmount = (float)(boss.Health / boss.MaxHealth);
        }
    }
}
