using TMPro;
using UnityEngine;

namespace FrogGame
{
    /// <summary>
    /// Shows the current first-time hint: a bobbing arrow and a pulsing ring on what to tap, and a speech bubble.
    /// Never blocks input.
    /// </summary>
    public class TutorialView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [Tooltip("Points down with its pivot at the tip.")]
        [SerializeField] private RectTransform pointer;
        [SerializeField] private RectTransform ring;
        [SerializeField] private RectTransform bubble;
        [SerializeField] private TMP_Text bubbleText;

        [Header("Text")]
        [SerializeField, TextArea] private string tapBugText = "Tap the bugs, or <color=#FFE066>SWIPE</color> to slice them!";
        [Tooltip("Used instead while swiping is turned off in the settings.")]
        [SerializeField, TextArea] private string tapOnlyText = "Tap the bugs to squash them!";
        [SerializeField, TextArea] private string frogTabText = "Enough coins for a frog!\nOpen the <color=#FFE066>Frogs</color> tab.";
        [SerializeField, TextArea] private string frogBuyText = "Buy a frog.\nIt eats bugs for you!";
        [SerializeField, TextArea] private string powerTabText = "You can afford a Frog Power!\nOpen the <color=#FFE066>Powers</color> tab.";
        [SerializeField, TextArea] private string giantText = "Frogs can't hurt the <color=#FFE066>GIANT</color>!\nOnly you can. Tap it, fast!";
        [SerializeField, TextArea] private string powerBuyText = "Level up a power to make\nevery frog stronger!";

        [SerializeField, TextArea] private string flingText = "Drag a frog upwards and let go\nto <color=#FFE066>FLING</color> it at the bugs!";
        [SerializeField, TextArea] private string batText = "Tap the frog as it falls:\nyour hero <color=#FFE066>BATS</color> it back up!";

        [SerializeField, TextArea] private string powerText = "Energy is ready!\nChoose a <color=#FFE066>SPECIAL ATTACK</color>!";

        [SerializeField, TextArea] private string hypeText = "Attack to <color=#FFE066>HYPE</color> your frogs!\nStop, and they doze off.";
        [SerializeField, TextArea] private string spotText = "Your dock is full!\nTap a <color=#FFE066>LOCKED SPOT</color>!";
        [SerializeField, TextArea] private string spotBuyText = "<color=#FFE066>Frog Capacity</color> opens\none more spot. Buy it!";
        [SerializeField, TextArea] private string spotScrollText = "Scroll to <color=#FFE066>Frog Capacity</color>\nto open one more spot!";
        [SerializeField, TextArea] private string fillSpotText = "New spot open!\nTap it to add a <color=#FFE066>FROG</color>.";

        [Header("Motion")]
        [SerializeField] private float bobDistance = 24f;
        [SerializeField] private float bobSpeed = 6f;
        [SerializeField] private float gap = 20f;
        [SerializeField] private float fadeSpeed = 6f;
        [Tooltip("Canvas units at the top kept clear for the coin counter.")]
        [SerializeField] private float topReserved = 300f;
        [Tooltip("Seconds between checks of which hint applies.")]
        [SerializeField] private float checkInterval = 0.25f;
        [Tooltip("World units a bug must be inside the pond's edges before the arrow points at it.")]
        [SerializeField] private float bugMargin = 1f;

        private UIContext context;
        private BottomDock dock;
        private RectTransform root;
        private TutorialStep step = TutorialStep.None;
        private BugController trackedBug;
        private float checkTimer, time;

        public void Initialize(UIContext uiContext, BottomDock bottomDock)
        {
            context = uiContext;
            dock = bottomDock;
            root = (RectTransform)transform;
            group.alpha = 0;
            group.blocksRaycasts = false;
            group.interactable = false;
            SetParts(false, false);
        }

        private void Update()
        {
            if (context == null) return;
            time += Time.unscaledDeltaTime;
            checkTimer -= Time.unscaledDeltaTime;
            if (checkTimer <= 0)
            {
                checkTimer = checkInterval;
                step = context.Tutorial.GetCurrent();
            }
            // Finishing a step hides it at once rather than at the next check.
            // Announcements use the same part of the screen.
            if (context.Announcements.IsAnnouncing || (step != TutorialStep.None && context.Tutorial.IsFinished(step))) step = TutorialStep.None;

            bool show = step != TutorialStep.None;
            group.alpha = Mathf.MoveTowards(group.alpha, show ? 1 : 0, fadeSpeed * Time.unscaledDeltaTime);
            if (!show) return;

            string text;
            bool hasTarget = FindTarget(out Vector2 screen, out text);
            bubbleText.text = text;
            SetParts(hasTarget, true);
            Place(hasTarget, screen);
        }

        /// <summary>Picks the screen point to point at for the current step, and the bubble's text.</summary>
        private bool FindTarget(out Vector2 screen, out string text)
        {
            screen = default;
            switch (step)
            {
                case TutorialStep.TapBug:
                    text = context.Input.SwipeEnabled ? tapBugText : tapOnlyText;
                    BugController bug = FindBug();
                    if (bug == null) return false;
                    screen = context.Pond.WorldToScreen(bug.transform.position);
                    return true;

                case TutorialStep.TapGiant:
                    text = giantText;
                    BugController giant = context.Giants.Current;
                    if (giant == null) return false;
                    screen = context.Pond.WorldToScreen(giant.transform.position);
                    return true;

                case TutorialStep.UsePower:
                    text = powerText;
                    RectTransform power = context.PowerBar.FindReady();
                    screen = power != null ? (Vector2)power.TransformPoint(power.rect.center) : default;
                    return power != null;

                case TutorialStep.FlingFrog:
                    text = flingText;
                    return PointAt(context.Tutorial.FindFrog(frog => frog.CanFling), out screen);

                case TutorialStep.BatFrog:
                    text = batText;
                    return PointAt(context.Tutorial.FindFrog(frog => frog.IsAirborne), out screen);

                case TutorialStep.HypeFrogs:
                    text = hypeText;
                    return PointAt(context.HypeView.Target, out screen);

                case TutorialStep.UnlockSpot:
                    if (dock.OpenPage is UpgradePage page && page.Sells(StatType.FrogSlots))
                    {
                        RectTransform buy = page.FindBuyTarget(StatType.FrogSlots);
                        text = buy != null ? spotBuyText : spotScrollText;
                        return PointAt(buy, out screen);
                    }
                    text = spotText;
                    return PointAt(context.Tutorial.FindSpot(false), out screen);

                case TutorialStep.FillSpot:
                    if (dock.OpenPage is FrogPage)
                        return FindShopTarget(open => open is FrogPage, frogTabText, frogBuyText, out screen, out text);
                    text = fillSpotText;
                    return PointAt(context.Tutorial.FindSpot(true), out screen);

                case TutorialStep.BuyFrog:
                    return FindShopTarget(page => page is FrogPage, frogTabText, frogBuyText, out screen, out text);

                case TutorialStep.BuyPower:
                    UpgradeTab tab = context.Tutorial.PowerTab;
                    return FindShopTarget(page => page is UpgradePage upgrades && upgrades.Tab == tab,
                        powerTabText, powerBuyText, out screen, out text);

                default:
                    text = "";
                    return false;
            }
        }

        private bool PointAt(FrogController frog, out Vector2 screen)
        {
            screen = frog != null ? context.Pond.WorldToScreen(frog.transform.position) : default;
            return frog != null;
        }

        private bool PointAt(FrogSlot slot, out Vector2 screen)
        {
            screen = slot != null ? context.Pond.WorldToScreen(slot.FrogAnchor.position) : default;
            return slot != null;
        }

        private static bool PointAt(RectTransform target, out Vector2 screen)
        {
            // Overlay canvas: world positions are screen pixels.
            screen = target != null ? (Vector2)target.TransformPoint(target.rect.center) : default;
            return target != null;
        }

        private bool FindShopTarget(System.Predicate<DockPage> match, string tabText, string buyText,
            out Vector2 screen, out string text)
        {
            DockPage open = dock.OpenPage;
            RectTransform target;
            if (open != null && match(open))
            {
                text = buyText;
                target = open.FindTutorialTarget();
            }
            else
            {
                text = tabText;
                target = dock.FindTabButton(match);
            }
            // Overlay canvas: world positions are screen pixels.
            screen = target != null ? (Vector2)target.TransformPoint(target.rect.center) : default;
            return target != null;
        }

        /// <summary>Keeps pointing at the same bug until it is gone, so the arrow does not jump around.</summary>
        private BugController FindBug()
        {
            // Bugs walk in from off screen: only point at ones well inside the pond.
            Rect area = context.Pond.PlayArea;
            area.xMin += bugMargin;
            area.xMax -= bugMargin;
            area.yMin += bugMargin;
            area.yMax -= bugMargin;
            if (trackedBug != null && trackedBug.IsAlive && area.Contains(trackedBug.transform.position)) return trackedBug;
            trackedBug = null;
            Vector2 centre = area.center;
            float best = float.MaxValue;
            foreach (BugController bug in context.Bugs.ActiveBugs)
            {
                if (!bug.IsAlive || !area.Contains(bug.transform.position)) continue;
                float distance = ((Vector2)bug.transform.position - centre).sqrMagnitude;
                if (distance >= best) continue;
                best = distance;
                trackedBug = bug;
            }
            return trackedBug;
        }

        private void Place(bool hasTarget, Vector2 screen)
        {
            Rect area = root.rect;
            Vector2 local;
            if (hasTarget) RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out local);
            else local = new Vector2(area.center.x, area.center.y + area.height * 0.15f);

            // Point down from above, unless the bubble would not fit between the target and the top counters.
            Vector2 size = bubble.rect.size;
            float offset = hasTarget ? gap + bobDistance + pointer.rect.height + 10 : 0;
            float top = area.yMax - topReserved;
            bool fromBelow = hasTarget && local.y + offset + size.y > top;
            float direction = fromBelow ? -1 : 1;
            float bob = (Mathf.Sin(time * bobSpeed) * 0.5f + 0.5f) * bobDistance;

            if (hasTarget)
            {
                pointer.anchoredPosition = ToAnchored(local + new Vector2(0, direction * (gap + bob)));
                pointer.localRotation = Quaternion.Euler(0, 0, fromBelow ? 180 : 0);
                ring.anchoredPosition = ToAnchored(local);
                float pulse = 1 + 0.15f * Mathf.Sin(time * bobSpeed * 0.7f);
                ring.localScale = new Vector3(pulse, pulse, 1);
            }

            float x = Mathf.Clamp(local.x, area.xMin + size.x / 2 + 16, area.xMax - size.x / 2 - 16);
            float y = local.y + direction * (offset + size.y / 2);
            y = Mathf.Clamp(y, area.yMin + size.y / 2 + 16, top - size.y / 2);
            bubble.anchoredPosition = ToAnchored(new Vector2(x, y));
        }

        /// <summary>Converts a point local to the root into an anchored position for children anchored at the centre.</summary>
        private Vector2 ToAnchored(Vector2 local) => local - root.rect.center;

        private void SetParts(bool target, bool text)
        {
            if (pointer.gameObject.activeSelf != target) pointer.gameObject.SetActive(target);
            if (ring.gameObject.activeSelf != target) ring.gameObject.SetActive(target);
            if (bubble.gameObject.activeSelf != text) bubble.gameObject.SetActive(text);
        }
    }
}
