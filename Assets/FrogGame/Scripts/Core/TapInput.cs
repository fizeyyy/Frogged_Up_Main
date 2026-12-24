using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace FrogGame
{
    /// <summary>
    /// Turns touches (several at once) and mouse clicks into attacks by the main frog, flung frogs,
    /// swipes that slice bugs, and taps on frogs and spots.
    /// </summary>
    public class TapInput : MonoBehaviour
    {
        private const float SlowMotion = 0.35f;
        private const string SwipeKey = "input.swipe";

        [SerializeField] private float slotTapRadius = 0.7f;
        [SerializeField] private float frogTapRadius = 0.6f;

        [Header("Flinging")]
        [SerializeField] private FlingAim aim;
        [Tooltip("World units the finger must move away from a frog before it counts as a fling.")]
        [SerializeField] private float dragDistance = 0.9f;
        [Tooltip("How close to a falling frog a tap must be to bat it back up.")]
        [SerializeField] private float batRadius = 1.4f;
        [Tooltip("Aiming slows time for at most this many real seconds.")]
        [SerializeField] private float slowMotionSeconds = 1.5f;

        [Header("Swiping")]
        [Tooltip("Copied for every finger.")]
        [SerializeField] private TrailRenderer swipeTrail;

        private readonly List<SwordSwipe> swipes = new List<SwordSwipe>();
        private bool swipeEnabled = true;
        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
        private PointerEventData pointer;
        private PondView pond;
        private BugSpawner bugs;
        private FrogManager frogs;
        private MainFrog mainFrog;
        private GameEvents events;

        private FrogController held;
        // The bug on the held frog's head: a tap means the bug, a drag means the frog.
        private BugController heldBug;
        private int heldBugId;
        // The finger holding the frog, or null for the mouse.
        private TouchControl heldTouch;
        private bool dragged;
        private float slowLeft;

        public void Initialize(PondView pondView, BugSpawner bugSpawner, FrogManager frogManager,
            MainFrog playerFrog, GameEvents gameEvents)
        {
            pond = pondView;
            bugs = bugSpawner;
            frogs = frogManager;
            mainFrog = playerFrog;
            events = gameEvents;
            swipeEnabled = PlayerPrefs.GetInt(SwipeKey, 1) == 1;
        }

        /// <summary>The player's setting. When off, only taps hurt bugs. Flinging frogs always works.</summary>
        public bool SwipeEnabled
        {
            get => swipeEnabled;
            set
            {
                swipeEnabled = value;
                PlayerPrefs.SetInt(SwipeKey, value ? 1 : 0);
                if (!value)
                    foreach (SwordSwipe swipe in swipes) swipe.End();
            }
        }

        private void Update()
        {
            // Time stands still while the game over window is open.
            if (pond == null || Time.timeScale == 0)
            {
                DropHeld();
                foreach (SwordSwipe swipe in swipes) swipe.End();
                return;
            }
            UpdateSwipes();
            if (Touchscreen.current != null)
                foreach (TouchControl touch in Touchscreen.current.touches)
                    if (touch.press.wasPressedThisFrame) Press(touch.position.ReadValue(), touch);
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                Press(Mouse.current.position.ReadValue(), null);

            UpdateHeld();
        }

        private void UpdateSwipes()
        {
            foreach (SwordSwipe swipe in swipes)
            {
                if (!swipe.IsActive) continue;
                bool pressed = swipe.Touch != null ? swipe.Touch.press.isPressed
                    : Mouse.current != null && Mouse.current.leftButton.isPressed;
                if (pressed) Swipe(swipe, swipe.Touch != null ? swipe.Touch.position.ReadValue() : Mouse.current.position.ReadValue());
                else swipe.End();
            }
        }

        /// <summary>Draws a swipe on to a screen position, cutting the bugs on the way.</summary>
        public void Swipe(SwordSwipe swipe, Vector2 screenPosition) =>
            swipe.Move(pond.ScreenToWorld(screenPosition), Time.unscaledDeltaTime, bugs.ActiveBugs, mainFrog);

        /// <summary>Returns null when swiping is turned off.</summary>
        public SwordSwipe BeginSwipe(Vector3 world, TouchControl touch)
        {
            if (!swipeEnabled) return null;
            SwordSwipe free = swipes.Find(swipe => !swipe.IsActive);
            if (free == null)
            {
                free = new SwordSwipe(Instantiate(swipeTrail, swipeTrail.transform.parent));
                swipes.Add(free);
            }
            free.Begin(touch, world, bugs.ActiveBugs);
            return free;
        }

        private void UpdateHeld()
        {
            if (held == null) return;
            if (!held.IsAlive || held.IsAirborne || (heldTouch == null && Mouse.current == null))
            {
                DropHeld();
                return;
            }
            Vector2 screen = heldTouch != null ? heldTouch.position.ReadValue() : Mouse.current.position.ReadValue();
            bool pressed = heldTouch != null ? heldTouch.press.isPressed : Mouse.current.leftButton.isPressed;
            if (pressed) Hold(screen);
            else Release(screen);
        }

        /// <summary>Starts a touch at a screen position, unless the UI covers it.</summary>
        public void Press(Vector2 screenPosition, TouchControl touch)
        {
            if (IsOverUI(screenPosition)) return;
            Vector3 world = pond.ScreenToWorld(screenPosition);

            FrogController falling = FindFallingFrog(world);
            if (falling != null)
            {
                mainFrog.Bat(falling);
                return;
            }

            BugController bug = FindBug(world);
            FrogController frog = FindFrog(world);
            // Bugs sit on the frogs' heads, so the closer of the two is meant.
            bool frogCloser = held == null && frog != null && bug != null
                && (frog.transform.position - world).sqrMagnitude < (bug.transform.position - world).sqrMagnitude;
            if (bug != null && !frogCloser)
            {
                BeginSwipe(world, touch);
                mainFrog.Attack(bug);
                return;
            }

            if (mainFrog.Contains(world))
            {
                BeginSwipe(world, touch);
                mainFrog.Attack();
                return;
            }

            if (frog != null)
            {
                // A second finger never steals the frog that is being aimed.
                if (held != null) return;
                held = frog;
                // Mid-fight, a tap on a bitten frog must not open its window.
                if (bug == null) bug = FindBitingBug(frog);
                heldBug = bug;
                heldBugId = bug != null ? bug.SpawnId : 0;
                heldTouch = touch;
                dragged = false;
                slowLeft = slowMotionSeconds;
                return;
            }

            foreach (FrogSlot slot in frogs.Slots)
            {
                if ((slot.FrogAnchor.position - world).sqrMagnitude > slotTapRadius * slotTapRadius) continue;
                events.RaiseSlotTapped(slot);
                return;
            }
            BeginSwipe(world, touch);
        }

        /// <summary>Updates the aim while a finger holds a frog.</summary>
        public void Hold(Vector2 screenPosition)
        {
            if (held == null) return;
            bool aiming = GetAim(screenPosition, out Vector2 direction) && held.CanFling;
            dragged |= aiming;
            slowLeft -= Time.unscaledDeltaTime;
            SetSlowMotion(aiming && slowLeft > 0);
            if (aiming) aim.Show(held.transform.position, direction, pond.PlayArea);
            else aim.Hide();
        }

        /// <summary>Flings the held frog, or opens its window when the finger did not move.</summary>
        public void Release(Vector2 screenPosition)
        {
            FrogController frog = held;
            BugController bug = heldBug;
            bool wasDragged = dragged, aimed = GetAim(screenPosition, out Vector2 direction);
            DropHeld();
            if (frog == null) return;
            if (aimed) frog.Launch(direction);
            // Dragging back onto the frog cancels the fling.
            else if (wasDragged) return;
            else if (bug == null) events.RaiseFrogTapped(frog);
            else if (bug.IsAlive && bug.SpawnId == heldBugId) mainFrog.Attack(bug);
        }

        private bool GetAim(Vector2 screenPosition, out Vector2 direction)
        {
            direction = Vector2.up;
            if (held == null) return false;
            Vector2 drag = pond.ScreenToWorld(screenPosition) - held.transform.position;
            if (drag.magnitude < dragDistance) return false;
            direction = FrogFlight.ClampDirection(drag);
            return true;
        }

        private void DropHeld()
        {
            if (held == null) return;
            held = null;
            heldBug = null;
            aim.Hide();
            SetSlowMotion(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) return;
            DropHeld();
            foreach (SwordSwipe swipe in swipes) swipe.End();
        }

        private void OnDestroy() => SetSlowMotion(false);

        private static void SetSlowMotion(bool slow)
        {
            // Never touches a game that something else has paused.
            if (slow && Time.timeScale == 1) Time.timeScale = SlowMotion;
            else if (!slow && Time.timeScale == SlowMotion) Time.timeScale = 1;
        }

        private FrogController FindFallingFrog(Vector3 world)
        {
            FrogController best = null;
            float bestDistance = batRadius * batRadius;
            foreach (FrogController frog in frogs.LivingFrogs)
            {
                if (!frog.CanBeBatted) continue;
                float distance = (frog.transform.position - world).sqrMagnitude;
                if (distance >= bestDistance) continue;
                best = frog;
                bestDistance = distance;
            }
            return best;
        }

        private BugController FindBug(Vector3 world)
        {
            BugController best = null;
            float bestDistance = float.MaxValue;
            foreach (BugController bug in bugs.ActiveBugs)
            {
                float distance = (bug.transform.position - world).magnitude;
                if (distance > bug.TapRadius || distance >= bestDistance) continue;
                best = bug;
                bestDistance = distance;
            }
            return best;
        }

        private BugController FindBitingBug(FrogController frog)
        {
            foreach (BugController bug in bugs.ActiveBugs)
                if (bug.IsBiting(frog)) return bug;
            return null;
        }

        private FrogController FindFrog(Vector3 world)
        {
            FrogController best = null;
            float bestDistance = frogTapRadius * frogTapRadius;
            foreach (FrogController frog in frogs.LivingFrogs)
            {
                if (frog.IsAirborne) continue;
                float distance = (frog.transform.position - world).sqrMagnitude;
                if (distance >= bestDistance) continue;
                best = frog;
                bestDistance = distance;
            }
            return best;
        }

        private bool IsOverUI(Vector2 screenPosition)
        {
            EventSystem system = EventSystem.current;
            if (system == null) return false;
            pointer ??= new PointerEventData(system);
            pointer.position = screenPosition;
            uiHits.Clear();
            system.RaycastAll(pointer, uiHits);
            return uiHits.Count > 0;
        }
    }
}
