using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FroggedUp
{
    /// <summary>The first screen: one button that starts the level the player has reached, with that level's boss waiting behind it.</summary>
    public class MenuScreen : MonoBehaviour
    {
        [SerializeField] private RunConfig config;
        [SerializeField] private Button play;
        [SerializeField] private TMP_Text level;
        [Tooltip("The boss of the current level is placed here.")]
        [SerializeField] private Transform bossPlace;
        [SerializeField] private Transform hero;
        [SerializeField] private string gameScene = "Pond3D";

        private BossRig boss;

        private void Awake()
        {
            Application.targetFrameRate = 60;
            int current = new PondProgress().GetLevel(config.LevelCount);
            EnemyData data = config.bosses[current - 1];
            level.text = $"LEVEL {current}\n<size=70%>{data.displayName}</size>";
            // Nothing updates it here, so it only stands there.
            boss = Instantiate(data.prefab, bossPlace).GetComponent<BossRig>();
            play.onClick.AddListener(() =>
            {
                play.interactable = false;
                SceneManager.LoadScene(gameScene);
            });
        }

        private void Update()
        {
            boss.Tick(false, false, Time.deltaTime);
            hero.localScale = new Vector3(1, 1 + Mathf.Sin(Time.time * 4) * 0.025f, 1);
        }
    }
}
