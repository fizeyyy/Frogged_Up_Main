using System;
using System.Collections;
using UnityEngine;

namespace FroggedUp
{
    /// <summary>
    /// Teaches a new player during the first battle. Every instruction waits for the moment it is about, and is remembered as soon as
    /// the player has followed it. When a moment takes too long to come, the guide helps it along instead of talking about it early.
    /// Does nothing in all other battles.
    /// </summary>
    public class BattleGuide : MonoBehaviour
    {
        [SerializeField] private TutorialOverlay overlay;
        [SerializeField] private Camera view;
        [SerializeField] private RunController run;
        [SerializeField] private LevelUpController levelUps;
        [SerializeField] private ExperienceSystem experience;
        [SerializeField] private HeroSpecials specials;
        [SerializeField] private SpecialsBar specialsBar;
        [SerializeField] private GodSlash godSlash;
        [SerializeField] private GodSlashButton godButton;

        [Header("Moving")]
        [Tooltip("Units the player has to walk.")]
        [SerializeField, Min(0.5f)] private float walkDistance = 5;

        [Header("Help when a moment does not come by itself")]
        [Tooltip("Seconds until experience arrives on its own.")]
        [SerializeField, Min(1)] private float levelUpPatience = 12;
        [Tooltip("Seconds after the boss has arrived until the God Slash charges on its own.")]
        [SerializeField, Min(1)] private float godSlashPatience = 9;
        [Tooltip("Share of its health the boss keeps until the God Slash was used.")]
        [SerializeField, Range(0, 1)] private float bossFloor = 0.45f;

        private PlayerAccount account;
        private HeroInput input;
        private PlayerMotor player;
        private EnemySystem enemies;
        private HelperSquad squad;
        private BossDirector boss;
        private bool teaches, helpsLevel, helpsSlash;
        private float waited, nudge;
        private AutoSpecial picked;
        private Sprite pickedIcon;
        private string pickedName;
        private Vector2 pickedFrom;

        /// <summary>The battle stands still while something is explained.</summary>
        public bool IsPausing { get; private set; }
        /// <summary>The first frog arrives in the middle of the battle, not at the start.</summary>
        public bool BringsFrog => teaches && !account.Knows(BattleLesson.SupportFrog);

        public void Initialize(PlayerAccount playerAccount, HeroInput heroInput, PlayerMotor motor, EnemySystem enemySystem, HelperSquad helpers, BossDirector director)
        {
            account = playerAccount;
            input = heroInput;
            player = motor;
            enemies = enemySystem;
            squad = helpers;
            boss = director;
            teaches = run.Battle != null && run.Battle.teaches;
            if (!teaches) return;
            run.HoldsBoss = true;
            run.HoldsTime = Needs(BattleLesson.Move);
            if (Needs(BattleLesson.GodSlash)) godSlash.ChargeLimit = 0.9f;
            levelUps.Opened += OnLevelUp;
            levelUps.Chosen += OnChosen;
            StartCoroutine(Play());
        }

        private bool Needs(BattleLesson lesson) => !account.Knows(lesson);

        private IEnumerator Play()
        {
            // Everything else is set up after the first frame.
            yield return null;
            if (Needs(BattleLesson.Move)) yield return TeachMoving();
            if (Needs(BattleLesson.LevelUp))
            {
                helpsLevel = true;
                while (Needs(BattleLesson.LevelUp) || levelUps.IsOpen) yield return null;
                helpsLevel = false;
            }
            if (Needs(BattleLesson.SupportFrog)) yield return TeachFrog();
            if (Needs(BattleLesson.Special)) yield return TeachSpecial();
            run.HoldsBoss = false;
            if (Needs(BattleLesson.GodSlash)) yield return TeachGodSlash();
        }

        private IEnumerator TeachMoving()
        {
            overlay.Swipe("MOVE", Application.isMobilePlatform ? "Drag anywhere to walk" : "Drag anywhere to walk, or use WASD");
            float walked = 0;
            Vector3 last = player.Position;
            while (walked < walkDistance)
            {
                yield return null;
                walked += Vector3.Distance(last, player.Position);
                last = player.Position;
                overlay.ShowsExample = input.Move == Vector2.zero;
            }
            account.Learn(BattleLesson.Move);
            run.HoldsTime = false;
            overlay.Say("NICE!", "Get close to the bugs.\nYour sword swings by itself.", 5);
        }

        private IEnumerator TeachFrog()
        {
            yield return new WaitForSeconds(0.8f);
            while (levelUps.IsOpen) yield return null;
            UnlockData leader = account.Leader;
            if (leader != null)
            {
                if (squad.Frogs.Count == 0) levelUps.Give(leader.card);
                HelperFrog frog = squad.Frogs[0];
                // Until it has landed.
                yield return new WaitForSeconds(0.5f);
                yield return Explain(done => overlay.Explain(frog.transform, view, 210, "A FRIEND JOINS YOU",
                    $"The {leader.displayName} is a support frog. It stays at your side and attacks by itself.", done));
                account.Learn(BattleLesson.SupportFrog);

                int hits = 0;
                void Count(Enemy enemy, DamageInfo hit)
                {
                    if (hit.kind == frog.Data.attackKind) hits++;
                }
                enemies.Hurt += Count;
                for (float left = 7; left > 0 && hits < 3; left -= Time.deltaTime) yield return null;
                enemies.Hurt -= Count;
            }
            account.Learn(BattleLesson.SupportFrog);
        }

        private IEnumerator TeachSpecial()
        {
            helpsLevel = true;
            while (picked == null || levelUps.IsOpen) yield return null;
            helpsLevel = false;

            // The bar shows the slot at the end of the next frame.
            Pause();
            yield return null;
            RectTransform slot = specialsBar.GetPlace(picked);
            overlay.Fly(pickedIcon, pickedFrom, slot);
            while (overlay.IsFlying) yield return null;
            yield return Explain(done => overlay.Explain(slot, "SPECIAL ATTACK SLOTS",
                $"{pickedName} is ready to go. It charges and attacks by itself, so you never have to tap it.", done));
            account.Learn(BattleLesson.Special);

            bool fired = false;
            void OnFired(AutoSpecial special) => fired |= special == picked;
            specials.Fired += OnFired;
            for (float left = 6; left > 0 && !fired; left -= Time.deltaTime) yield return null;
            specials.Fired -= OnFired;
            if (fired) overlay.Say(pickedName.ToUpperInvariant() + "!", "See? All by itself.", 2.5f);
            yield return new WaitForSeconds(2.5f);
        }

        private IEnumerator TeachGodSlash()
        {
            while (boss.Boss == null) yield return null;
            boss.Boss.HealthFloor = boss.Boss.MaximumHealth * bossFloor;
            // First a look at the boss and its name.
            yield return new WaitForSeconds(4);
            godSlash.ChargeLimit = 1;
            helpsSlash = true;
            while (!godSlash.IsReady || levelUps.IsOpen) yield return null;
            helpsSlash = false;

            bool used = false;
            void OnUsed() => used = true;
            godSlash.Used += OnUsed;
            godButton.WorksWhilePaused = true;
            Pause();
            overlay.Point(godButton.Place, "GOD SLASH IS READY", "Every bug you beat charges it.\nTap it now!");
            while (!used) yield return null;
            godSlash.Used -= OnUsed;
            godButton.WorksWhilePaused = false;
            overlay.Hide();
            account.Learn(BattleLesson.GodSlash);
            Resume();
            while (godSlash.IsStriking) yield return null;
            boss.Boss.HealthFloor = 0;
            yield return new WaitForSeconds(0.6f);
            if (!run.IsOver && !boss.IsDefeated) overlay.Say("WHAT A HIT!", "Now finish the boss.", 3);
        }

        // ---------------------------------------------------------------- level-ups

        private void OnLevelUp()
        {
            overlay.Hide();
            int special = -1;
            for (int i = 0; i < levelUps.Offer.Count; i++)
                if (levelUps.Offer[i] is SpecialCard && levelUps.Deck.GetLevel(levelUps.Offer[i]) == 0) special = i;
            if (Needs(BattleLesson.Special) && special >= 0)
            {
                levelUps.Filter = card => card is SpecialCard;
                overlay.Point(levelUps.GetPlace(special), "SPECIAL ATTACK", $"Pick {levelUps.Offer[special].title}. It goes into one of your special attack slots.");
            }
            else if (Needs(BattleLesson.LevelUp))
                overlay.Suggest(levelUps.GetPlace(1), "", "Tap the power-up you like.\nIt lasts for this battle.");
        }

        private void OnChosen(RunCard card)
        {
            overlay.Hide();
            levelUps.Filter = null;
            account.Learn(BattleLesson.LevelUp);
            if (picked != null || !Needs(BattleLesson.Special) || card is not SpecialCard chosen) return;
            foreach (AutoSpecial special in specials.All)
                if (special.Kind == chosen.special) picked = special;
            pickedName = chosen.title;
            pickedIcon = chosen.icon;
            pickedFrom = new Vector2(Screen.width, Screen.height) / 2;
        }

        // ---------------------------------------------------------------- pausing and helping

        private IEnumerator Explain(Action<Action> show)
        {
            while (levelUps.IsOpen) yield return null;
            Pause();
            bool done = false;
            show(() => done = true);
            while (!done) yield return null;
            Resume();
        }

        private void Pause()
        {
            IsPausing = true;
            Time.timeScale = 0;
        }

        private void Resume()
        {
            IsPausing = false;
            Time.timeScale = 1;
        }

        private void Update()
        {
            if (!teaches || IsPausing || levelUps.IsOpen || run.IsOver || !helpsLevel && !helpsSlash)
            {
                if (!helpsLevel && !helpsSlash) waited = 0;
                return;
            }
            waited += Time.deltaTime;
            if (helpsSlash && waited > godSlashPatience) godSlash.AddCharge(Time.deltaTime * 0.2f);
            nudge -= Time.deltaTime;
            if (!helpsLevel || waited < levelUpPatience || nudge > 0) return;
            nudge = 0.3f;
            experience.Add(1);
        }

        private void OnDestroy()
        {
            if (IsPausing) Time.timeScale = 1;
        }
    }
}
