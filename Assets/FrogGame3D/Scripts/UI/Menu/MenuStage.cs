using UnityEngine;

namespace FroggedUp
{
    /// <summary>The place behind the menu: the main frog in its outfit and the next boss. Moves the camera to the frog for some pages.</summary>
    public class MenuStage : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private Transform hero;
        [SerializeField] private HeroOutfit outfit;
        [Tooltip("The boss of the current level is placed here.")]
        [SerializeField] private Transform bossPlace;

        [Header("Close view of the frog")]
        [Tooltip("Half the height of the picture, in units.")]
        [SerializeField, Min(0.5f)] private float closeSize = 4.3f;
        [Tooltip("Where the middle of the frog is on the screen. 1 = top.")]
        [SerializeField, Range(0, 1)] private float closeHeight = 0.75f;
        [SerializeField, Min(0)] private float middle = 1.1f;
        [Tooltip("How far the frog turns to show its cape.")]
        [SerializeField] private float backTurn = 150f;
        [SerializeField, Min(0.1f)] private float speed = 9f;

        private const float CelebrationSeconds = 0.9f;

        private float celebration = CelebrationSeconds;
        private Vector3 farPosition;
        private float farSize, frontAngle, zoom;
        private BossRig boss;

        public HeroOutfit Outfit => outfit;
        /// <summary>Whether the camera looks at the frog alone.</summary>
        public bool IsClose { get; set; }
        /// <summary>Whether the frog shows its back.</summary>
        public bool ShowsBack { get; set; }

        public void Initialize(EnemyData bossData)
        {
            farPosition = view.transform.position;
            farSize = view.orthographicSize;
            frontAngle = hero.localEulerAngles.y;
            // Nothing updates it here, so it only stands there.
            boss = Instantiate(bossData.prefab, bossPlace).GetComponent<BossRig>();
        }

        /// <summary>The frog has a new model: it jumps and spins around once.</summary>
        public void Celebrate() => celebration = 0;

        private void Update()
        {
            zoom = Mathf.Lerp(zoom, IsClose ? 1 : 0, 1 - Mathf.Exp(-speed * Time.deltaTime));
            Transform eye = view.transform;
            Vector3 closePosition = hero.position + Vector3.up * middle - eye.forward * 25 - eye.up * ((closeHeight - 0.5f) * 2 * closeSize);
            eye.position = Vector3.Lerp(farPosition, closePosition, zoom);
            view.orthographicSize = Mathf.Lerp(farSize, closeSize, zoom);

            bool showBoss = zoom < 0.5f;
            if (bossPlace.gameObject.activeSelf != showBoss) bossPlace.gameObject.SetActive(showBoss);
            if (showBoss) boss.Tick(false, false, Time.deltaTime);
            hero.localScale = new Vector3(1, 1 + Mathf.Sin(Time.time * 4) * 0.025f, 1);
            Quaternion turn = Quaternion.Euler(0, frontAngle + (ShowsBack ? backTurn : 0), 0);
            if (celebration >= CelebrationSeconds)
            {
                hero.localRotation = Quaternion.Slerp(hero.localRotation, turn, 1 - Mathf.Exp(-speed * Time.deltaTime));
                return;
            }
            celebration += Time.deltaTime;
            float t = Mathf.Clamp01(celebration / CelebrationSeconds);
            hero.localRotation = turn * Quaternion.Euler(0, 360 * FrogGame.Easing.OutCubic(t), 0);
            hero.localScale *= 1 + 0.25f * Mathf.Sin(t * Mathf.PI);
        }
    }
}
