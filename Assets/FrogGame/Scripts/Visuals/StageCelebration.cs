using System;
using UnityEngine;

namespace FrogGame
{
    /// <summary>
    /// What the world does when a stage begins: the sky changes to a new place, the clouds rush by,
    /// and a shockwave from the main frog pushes the bugs back.
    /// </summary>
    public class StageCelebration : MonoBehaviour
    {
        [Serializable]
        private class Place
        {
            public string name;
            [Tooltip("Multiplies the background picture. White leaves it unchanged.")]
            public Color tint = Color.white;
            [Tooltip("Light around the horizon. Alpha is its strength.")]
            public Color glow = Color.clear;
        }

        [Tooltip("One per stage. Starts again after the last one.")]
        [SerializeField] private Place[] places;
        [SerializeField] private SpriteRenderer background;
        [SerializeField] private SpriteRenderer cloudLayer;
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private BackgroundClouds clouds;
        [SerializeField] private ParticleSystem confetti;

        [Header("Transition")]
        [SerializeField, Min(0.1f)] private float skySeconds = 1.6f;
        [Tooltip("Extra cloud speed at the start of a stage, in art pixels per second.")]
        [SerializeField, Min(0)] private float cloudRush = 220f;
        [Tooltip("How far the shockwave pushes small bugs back up. 0 turns it off.")]
        [SerializeField, Min(0)] private float pushBack = 2.5f;

        private ProgressionManager progression;
        private BugSpawner bugs;
        private MainFrog mainFrog;
        private CombatEffects effects;
        private VfxManager vfx;
        private PondView pond;
        private Color fromTint, fromGlow;
        private int shownStage;
        private float blend = 1, waveTime = float.MaxValue;
        private int wavesLeft;

        public string GetPlaceName(int stage) => places.Length > 0 ? GetPlace(stage).name : "";

        public void Initialize(GameEvents events, ProgressionManager progressionManager, BugSpawner bugSpawner, MainFrog playerFrog,
            CombatEffects combatEffects, VfxManager vfxManager, PondView pondView)
        {
            progression = progressionManager;
            bugs = bugSpawner;
            mainFrog = playerFrog;
            effects = combatEffects;
            vfx = vfxManager;
            pond = pondView;
            events.OnStageStarted += (_, __) => Celebrate();
        }

        private Place GetPlace(int stage) => places[(stage - 1) % places.Length];

        private void Celebrate()
        {
            clouds.Rush(cloudRush, skySeconds);
            pond.Shake(0.45f);
            wavesLeft = 3;
            waveTime = 0;

            Rect area = pond.PlayArea;
            for (int i = 0; i < 6; i++)
                vfx.Play(confetti, new Vector3(Mathf.Lerp(area.xMin + 1, area.xMax - 1, i / 5f),
                    area.center.y + (i % 2 == 0 ? 1.5f : 3f), 0), Color.white);

            if (pushBack <= 0) return;
            foreach (BugController bug in bugs.ActiveBugs) bug.Knock(pushBack);
        }

        private void Update()
        {
            if (progression == null || places.Length == 0) return;
            if (wavesLeft > 0)
            {
                waveTime -= Time.deltaTime;
                if (waveTime <= 0)
                {
                    effects.Ring(mainFrog.transform.position + Vector3.up, 7 - wavesLeft, new Color(1f, 0.87f, 0.35f));
                    wavesLeft--;
                    waveTime = 0.13f;
                }
            }

            // Followed here rather than by event, so that losing a stage and loading a save work too.
            int stage = progression.Stage;
            if (stage != shownStage)
            {
                fromTint = background.color;
                fromGlow = glow.color;
                blend = shownStage == 0 ? 1 : 0;
                shownStage = stage;
            }
            else if (blend >= 1) return;

            blend = Mathf.Clamp01(blend + Time.deltaTime / skySeconds);
            Place place = GetPlace(stage);
            background.color = cloudLayer.color = Color.Lerp(fromTint, place.tint, blend);
            glow.color = Color.Lerp(fromGlow, place.glow, blend);
        }
    }
}
